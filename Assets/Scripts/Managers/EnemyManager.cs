using UnityEngine;
using System.Collections.Generic;
using Sisus.Init;
using OverlayHeroes.Core;
using System;

namespace OverlayHeroes.Runtime
{

[Service]
public class EnemyManager : MonoBehaviour<GameSettings, EnemySpawnPositionService>
{
    private const int WaveSpawnRetries = 2;

    public List<Enemy> m_Enemies { get; private set; }
    public int MaxPartySize { get; private set; }
    Transform m_EnemyContainer;
    [SerializeField] List<Transform> enemySpawnSlots;

    GameSettings m_GameSettings;
    internal float Difficulty => Mathf.Max(.01f, m_GameSettings?.gameSettings?.EnemyDifficulty ?? 1f);
    GameManager m_GameManager;
    EnemySpawnPositionService m_SpawnPositionService;
    IDisposable characterSizeSubscription;
    Guid rosterEncounter;

    protected override void Init(GameSettings gameSettings, EnemySpawnPositionService spawnPositionService)
    {
        this.m_GameSettings = gameSettings;
        this.m_SpawnPositionService = spawnPositionService;
    }

    internal int GetWaveCapacity(int partyCapacity)
    {
        List<Transform> slots = m_SpawnPositionService?.spawnSlots;
        Transform parent = slots != null && slots.Count > 0 && slots[0] != null ? slots[0].parent : null;
        int capacity = 0;
        while (capacity < partyCapacity && GameManager.HasSpawnSlots(slots, parent, capacity + 1))
            capacity++;
        return capacity;
    }

    public void InitializeEnemyManager(int maxEnemiesInParty, GameManager gameManager)
    {
        m_GameManager = gameManager;
        m_Enemies = new List<Enemy>();
        MaxPartySize = maxEnemiesInParty;

        characterSizeSubscription = RuntimeEvents.CharacterSizeChanged.Subscribe(ResizeEnemies);

        enemySpawnSlots = m_SpawnPositionService?.spawnSlots;
        m_EnemyContainer = enemySpawnSlots != null && enemySpawnSlots.Count > 0 && enemySpawnSlots[0] != null
            ? enemySpawnSlots[0].parent : null;
    }

    private void OnDestroy()
    {
        characterSizeSubscription?.Dispose();
    }

    public void SpawnWave(EnemyWave wave)
    {
        if (TrySpawnWave(wave, Guid.Empty))
            PublishSpawned();
    }

    internal void PublishSpawned() => RuntimeEvents.EnemyPartySpawned.PublishSafely(m_Enemies, Debug.LogException);

    internal bool TrySpawnWave(EnemyWave wave, Guid encounter)
    {
        if (wave?.m_Enemies == null || wave.m_Enemies.Count == 0 || m_Enemies == null)
        {
            Debug.LogWarning("Cannot spawn wave: no enemy prefabs or roster are available.");
            return false;
        }

        int available = MaxPartySize - m_Enemies.Count;
        int requested = Mathf.Min(available, wave.m_Enemies.Count);
        if (requested <= 0 || m_GameManager == null || m_GameSettings == null || m_GameSettings.gameSettings == null ||
            !GameManager.HasSpawnSlots(enemySpawnSlots, m_EnemyContainer, m_Enemies.Count + requested))
        {
            Debug.LogWarning("Cannot spawn wave: party is full or spawn settings or slots are unavailable.");
            return false;
        }

        var earnedEssence = m_GameManager.Economy?.EssenceEarned ?? System.Numerics.BigInteger.Zero;
        foreach (Enemy enemy in m_Enemies)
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
                int slot = m_Enemies.Count + staged.Count;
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
            for (int i = 0; i < staged.Count; i++)
                if (levels[i] > 1)
                    staged[i].ApplySpawnLevel(levels[i]);

            if (encounter != Guid.Empty && !m_GameManager.CanCommitWave(encounter))
            {
                foreach (Enemy enemy in staged)
                    GameManager.DiscardActor(enemy);
                return false;
            }

            if (encounter != Guid.Empty)
                rosterEncounter = encounter;
            m_Enemies.AddRange(staged);
            OrderEnemies();
            return true;
        }
        return false;
    }

    public void ResizeEnemies(float _)
    {
        foreach (Enemy hero in m_Enemies)
        {
            hero.transform.localScale = Vector3.one * m_GameSettings.gameSettings.CharacterSize;
        }
    }

    internal void EnemyDied(Enemy enemy, DamageInfo damage)
    {
        if (!PartyRetirement.Retire(m_Enemies, enemy)) return;
        bool wiped = m_Enemies.Count == 0;
        Guid encounter = rosterEncounter;
        if (wiped)
            rosterEncounter = Guid.Empty;
        CombatEvents.EnemyDefeated.PublishSafely(damage, Debug.LogException);
        if (wiped)
            RuntimeEvents.EnemyPartyWiped.PublishSafely(encounter, Debug.LogException);
    }

    public List<Enemy> GetEnemyList()
    {
        return m_Enemies;
    }

    public Actor GetEnemyAtPosition(int index)
    {
        if (index < 0 || index >= m_Enemies.Count)
            return null;

        if (m_Enemies[index] != null)
            return m_Enemies[index];

        return null;
    }

    private void OrderEnemies()
    {
        Logging.Instance.Log("Ordering enemies", LoggingLevel.Verbose);

        // order party by preferred position
        for (int i = 0; i < m_Enemies.Count; i++)
        {
            for (int j = 0; j < m_Enemies.Count - 1; j++)
            {
                if (m_Enemies[j].GetPreferredPosition() > m_Enemies[j + 1].GetPreferredPosition())
                {
                    Enemy temp = m_Enemies[j];
                    m_Enemies[j] = m_Enemies[j + 1];
                    m_Enemies[j + 1] = temp;
                }
            }
        }

        // set hero positions
        for (int i = 0; i < m_Enemies.Count; i++)
        {
            m_Enemies[i].transform.position = enemySpawnSlots[i].position;
        }
    }

    public void ResetEnemies()
    {
        rosterEncounter = Guid.Empty;
        while (m_Enemies.Count > 0)
        {
            int last = m_Enemies.Count - 1;
            Enemy enemy = m_Enemies[last];
            m_Enemies.RemoveAt(last);
            if (enemy != null)
                GameManager.DiscardActor(enemy);
        }
    }
}
}
