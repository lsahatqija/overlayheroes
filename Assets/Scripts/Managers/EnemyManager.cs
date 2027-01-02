using UnityEngine;
using System.Collections.Generic;
using Sisus.Init;
using OverlayHeroes.Core;
using System;
using System.Linq;
using OverlayHeroes.Platform;

namespace OverlayHeroes.Runtime
{

public class EnemyManager : MonoBehaviour<GameSettings, EnemySpawnPositionService>
{
    private const int WaveSpawnRetries = 2;

    private List<Enemy> enemies { get; set; }
    public IReadOnlyList<Enemy> m_Enemies { get; private set; }
    public int MaxPartySize { get; private set; }
    Transform m_EnemyContainer;
    [SerializeField] List<Transform> enemySpawnSlots;

    GameSettings m_GameSettings;
    internal float Difficulty => Mathf.Max(.01f, m_GameSettings?.gameSettings?.EnemyDifficulty ?? 1f);
    GameManager m_GameManager;
    EnemySpawnPositionService m_SpawnPositionService;
    IDisposable characterSizeSubscription;
    IDisposable characterSpacingSubscription;
    Guid rosterEncounter;
    PresentationExpiry pendingWipe;

    protected override void Init(GameSettings gameSettings, EnemySpawnPositionService spawnPositionService)
    {
        this.m_GameSettings = gameSettings;
        this.m_SpawnPositionService = spawnPositionService;
    }

    public void InitializeEnemyManager(int maxEnemiesInParty, GameManager gameManager)
    {
        m_GameManager = gameManager;
        enemies = new List<Enemy>();
        m_Enemies = enemies.AsReadOnly();
        MaxPartySize = maxEnemiesInParty;

        characterSizeSubscription?.Dispose();
        characterSpacingSubscription?.Dispose();
        characterSizeSubscription = RuntimeEvents.CharacterSizeChanged.Subscribe(ResizeEnemies);
        characterSpacingSubscription = RuntimeEvents.CharacterSpacingChanged.Subscribe(_ => PlaceEnemiesInSlots());

        enemySpawnSlots = m_SpawnPositionService?.spawnSlots;
        m_EnemyContainer = enemySpawnSlots != null && enemySpawnSlots.Count > 0 && enemySpawnSlots[0] != null
            ? enemySpawnSlots[0].parent : null;
    }

    private void OnDestroy()
    {
        characterSizeSubscription?.Dispose();
        characterSpacingSubscription?.Dispose();
        pendingWipe = null;
    }

    public void SpawnWave(EnemyWave wave)
    {
        if (TrySpawnWave(wave, Guid.Empty))
            PublishSpawned();
    }

    internal void PublishSpawned()
    {
        RuntimeEvents.EnemyRosterSpawned.PublishSafely(new List<Enemy>(enemies).AsReadOnly(), Debug.LogException);
    }

    internal bool TrySpawnWave(EnemyWave wave, Guid encounter)
    {
        if (wave?.m_Enemies == null || wave.m_Enemies.Count == 0 || enemies == null)
        {
            Debug.LogWarning("Cannot spawn wave: no enemy prefabs or roster are available.");
            return false;
        }

        int available = MaxPartySize - enemies.Count;
        int requested = Mathf.Min(available, wave.m_Enemies.Count);
        if (requested <= 0 || m_GameManager == null || m_GameSettings == null || m_GameSettings.gameSettings == null ||
            !GameManager.HasSpawnSlots(enemySpawnSlots, m_EnemyContainer, enemies.Count + requested))
        {
            Debug.LogWarning("Cannot spawn wave: party is full or spawn settings or slots are unavailable.");
            return false;
        }

        var earnedEssence = m_GameManager.Economy?.EssenceEarned ?? System.Numerics.BigInteger.Zero;
        foreach (Enemy enemy in enemies)
            earnedEssence -= LevelingService.CostThroughLevel(enemy.currentLevel.Value);
        var staged = new List<Enemy>(requested);
        for (int retry = 0; retry <= WaveSpawnRetries; retry++)
        {
            if (encounter != Guid.Empty && !m_GameManager.CanCommitWave(encounter))
                return false;

            bool finalAttempt = retry == WaveSpawnRetries;
            bool failed = false;
            foreach (GameObject prefab in wave.m_Enemies)
            {
                if (staged.Count == requested)
                    break;
                if (encounter != Guid.Empty && !m_GameManager.CanCommitWave(encounter))
                {
                    failed = true;
                    break;
                }
                int slot = enemies.Count + staged.Count;
                if (m_GameManager.TryCreateActor(prefab, m_EnemyContainer, enemySpawnSlots[slot].position,
                        m_GameSettings.gameSettings.CharacterSize, out Enemy enemy))
                {
                    staged.Add(enemy);
                }
                else if (!finalAttempt)
                {
                    failed = true;
                    break;
                }
            }

            if (failed)
            {
                foreach (Enemy enemy in staged)
                    GameManager.DiscardActor(enemy);
                staged.Clear();
                continue;
            }

            if (staged.Count == 0)
            {
                Debug.LogWarning("Wave spawn produced no ready enemies after retries.");
                return false;
            }

            int[] levels = LevelingService.AllocateWaveLevels(earnedEssence, staged.Count);
            var party = m_GameManager.Heroes?.GetHeroParty();
            int highestHeroLevel = party?.Where(hero => hero != null)
                .Select(hero => hero.currentLevel.Value).DefaultIfEmpty(1).Max() ?? 1;
            long maxEnemyLevel = Math.Min(int.MaxValue, highestHeroLevel + highestHeroLevel / 10L);
            int catchUp = 0;
            if (Constants.EnablePartialEnemyCatchUp && party != null)
            {
                double heroLevel = party.Where(hero => hero != null && hero.IsAlive)
                    .Select(hero => (double)hero.currentLevel.Value).DefaultIfEmpty(1d).Average();
                catchUp = LevelingService.PartialCatchUp(heroLevel, levels.Average());
            }

            for (int i = 0; i < staged.Count; i++)
            {
                int level = (int)Math.Min(maxEnemyLevel, (long)levels[i] + catchUp);
                if (level > 1)
                    staged[i].ApplySpawnLevel(level);
            }

            if (encounter != Guid.Empty && !m_GameManager.CanCommitWave(encounter))
            {
                foreach (Enemy enemy in staged)
                    GameManager.DiscardActor(enemy);
                return false;
            }

            pendingWipe = null;
            if (encounter != Guid.Empty)
                rosterEncounter = encounter;
            enemies.AddRange(staged);
            foreach (Enemy enemy in staged)
                m_GameManager.TarotLoadout.AddEnemy(enemy.CombatantState.Modifiers);
            OrderEnemies();
            return true;
        }
        return false;
    }

    public void ResizeEnemies(float _)
    {
        foreach (Enemy hero in enemies)
        {
            hero.transform.localScale = Vector3.one * m_GameSettings.gameSettings.CharacterSize;
        }
    }

    internal void EnemyDied(Enemy enemy, DamageInfo damage)
    {
        if (!PartyRetirement.Retire(enemies, enemy)) return;
        m_GameManager.TarotLoadout.RemoveEnemy(enemy.CombatantState?.Modifiers);
        if (enemies.Count == 0)
        {
            Guid encounter = rosterEncounter;
            var expiry = enemy.GetComponent<PresentationExpiry>();
            pendingWipe = expiry;
            expiry.Completed += () => CompleteWipe(expiry, encounter);
        }

        m_GameManager.AwardEnemyDefeat(enemy, damage);
        CombatEvents.EnemyDefeated.PublishSafely(damage, Debug.LogException);
    }

    private void CompleteWipe(PresentationExpiry expiry, Guid encounter)
    {
        if (pendingWipe != expiry || rosterEncounter != encounter || enemies.Count != 0)
            return;

        pendingWipe = null;
        rosterEncounter = Guid.Empty;
        m_GameManager.WaveCompleted(encounter);
        RuntimeEvents.EnemyPartyWiped.PublishSafely(encounter, Debug.LogException);
    }

    internal bool IsAwaitingWipe(Guid encounter) => pendingWipe != null && rosterEncounter == encounter;

    public IReadOnlyList<Enemy> GetEnemyList()
    {
        return m_Enemies;
    }

    internal int IndexOf(Enemy enemy) => enemies.IndexOf(enemy);

    public Actor GetEnemyAtPosition(int index)
    {
        if (index < 0 || index >= enemies.Count)
            return null;

        if (enemies[index] != null)
            return enemies[index];

        return null;
    }

    private void OrderEnemies()
    {
        Logging.Instance.Log("Ordering enemies", LoggingLevel.Verbose);

        // order party by preferred position
        for (int i = 0; i < enemies.Count; i++)
        {
            for (int j = 0; j < enemies.Count - 1; j++)
            {
                if (enemies[j].GetPreferredPosition() > enemies[j + 1].GetPreferredPosition())
                {
                    Enemy temp = enemies[j];
                    enemies[j] = enemies[j + 1];
                    enemies[j + 1] = temp;
                }
            }
        }

        PlaceEnemiesInSlots();
    }

    void PlaceEnemiesInSlots()
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            enemies[i].transform.position = enemySpawnSlots[i].position;
        }
    }

    public void ResetEnemies()
    {
        var expiry = pendingWipe;
        pendingWipe = null;
        if (expiry != null)
            Destroy(expiry.gameObject);
        rosterEncounter = Guid.Empty;
        while (enemies.Count > 0)
        {
            int last = enemies.Count - 1;
            Enemy enemy = enemies[last];
            enemies.RemoveAt(last);
            if (enemy != null)
            {
                m_GameManager?.TarotLoadout.RemoveEnemy(enemy.CombatantState?.Modifiers);
                GameManager.DiscardActor(enemy);
            }
        }
    }
}
}
