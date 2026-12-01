using UnityEngine;
using Sisus.Init;
using System;
using OverlayHeroes.Progression;
using OverlayHeroes.Core;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

[Service]
public class GameManager : MonoBehaviour<LevelManager, EnemyManager, HeroManager, EconomyManager>
{
    LevelManager m_LevelManager;
    HeroManager m_HeroManager;
    EnemyManager m_EnemyManager;
    EconomyManager m_EconomyManager;
    IDisposable heroRecruitedSubscription;
    IDisposable heroPartyWipedSubscription;
    IDisposable enemyPartyWipedSubscription;
    bool waitingForNextWave;
    bool waveScheduled;
    EnemyWave pendingWave;
    Guid pendingEncounter;
    Guid activeEncounter;
    float waveSecondsRemaining;
    private const float WaveLeadInSeconds = 5f;

    [SerializeField] public int maxHeroesInParty = 4;
    [SerializeField] public int maxEnemiesInParty = 4;
    [SerializeField] ProgressionPresentationDelays progressionDelays = new ProgressionPresentationDelays();

    public int currentLevel = 1;

    public GameState CurrentGameState { get; private set; } = GameState.Intro;
    internal bool IsEncounterResting => waitingForNextWave ||
        CurrentGameState == GameState.Victory || CurrentGameState == GameState.Resting;
    internal bool CanCommitWave(Guid encounter) => encounter != Guid.Empty && encounter == pendingEncounter &&
        !waveScheduled && (CurrentGameState == GameState.Fight || CurrentGameState == GameState.Victory ||
                           CurrentGameState == GameState.Resting);

    internal bool NotifyWaveSpawned(Guid encounter)
    {
        if (!CanCommitWave(encounter))
            return false;

        pendingEncounter = Guid.Empty;
        activeEncounter = encounter;
        bool wasResting = waitingForNextWave;
        if (wasResting)
            SetPartyResting(false);
        if (activeEncounter == encounter && (CurrentGameState == GameState.Victory || CurrentGameState == GameState.Resting))
            RequestGameStateChange(GameState.Fight);
        return activeEncounter == encounter && CurrentGameState == GameState.Fight;
    }

    internal EconomyManager Economy => m_EconomyManager;

    protected override void Init(LevelManager firstArgument, EnemyManager secondArgument, HeroManager thirdArgument, EconomyManager fourthArgument)
    {
        this.m_LevelManager = firstArgument;
        this.m_EnemyManager = secondArgument;
        this.m_HeroManager = thirdArgument;
        this.m_EconomyManager = fourthArgument;
    }

    private void Start()
    {
        InitializeGameManager();
        //InitializeManagers();
    }

    private void LateUpdate() => AdvanceWaveCountdown(Time.deltaTime);

    private void AdvanceWaveCountdown(float elapsed)
    {
        if (!waveScheduled || m_HeroManager.IsDialogueActive)
            return;

        waveSecondsRemaining -= elapsed;
        if (waveSecondsRemaining > 0f)
            return;

        EnemyWave wave = pendingWave;
        Guid encounter = pendingEncounter;
        pendingWave = null;
        waveScheduled = false;
        if (CanCommitWave(encounter))
            m_EnemyManager.SpawnWave(wave, encounter);
        if (pendingEncounter == encounter)
            pendingEncounter = Guid.Empty;
    }

    private Guid ScheduleWave(EnemyWave wave, float additionalDelay)
    {
        pendingWave = wave;
        pendingEncounter = Guid.NewGuid();
        waveSecondsRemaining = WaveLeadInSeconds + Mathf.Max(0f, additionalDelay);
        waveScheduled = true;
        return pendingEncounter;
    }

    private void SetPartyResting(bool resting)
    {
        waitingForNextWave = resting;
        List<Hero> party = m_HeroManager != null ? m_HeroManager.GetHeroParty() : null;
        if (party == null)
            return;

        foreach (Hero hero in party.ToArray())
        {
            if (waitingForNextWave != resting)
                break;
            if (hero != null)
            {
                try { hero.SetEncounterResting(resting); }
                catch (Exception exception) { Debug.LogException(exception, hero); }
            }
        }
    }

    private void CancelWaveCountdown()
    {
        pendingWave = null;
        pendingEncounter = Guid.Empty;
        activeEncounter = Guid.Empty;
        waveScheduled = false;
        waveSecondsRemaining = 0f;
        if (waitingForNextWave)
            SetPartyResting(false);
    }

    private void OnDisable() => CancelWaveCountdown();

    private bool InitializeManagers()
    {
        int enemyCapacity = m_EnemyManager.GetWaveCapacity(maxEnemiesInParty);
        if (!m_LevelManager.TryInitializeLevelManager(RuntimeAssets.Catalog?.zones, enemyCapacity))
            return false;

        m_HeroManager.InitializeHeroManager(maxHeroesInParty, this);
        m_EnemyManager.InitializeEnemyManager(maxEnemiesInParty, this);
        m_EconomyManager.InitializeEconomyManager();
        return true;
    }

    internal bool TryCreateActor<T>(GameObject prefab, Transform parent, Vector3 position, float scale, out T actor,
        int initialLevel = 1)
        where T : Actor
    {
        actor = null;
        if (m_HeroManager == null || m_EnemyManager == null)
        {
            Debug.LogWarning("Cannot spawn actor: roster services are unavailable.");
            return false;
        }
        if (prefab == null || !prefab.activeSelf || !prefab.TryGetComponent(out T prototype) || !prototype.enabled)
        {
            string prefabName = prefab == null ? "<missing prefab>" : prefab.name;
            Debug.LogWarning($"Cannot spawn {prefabName}: expected an active {typeof(T).Name}.");
            return false;
        }

        try
        {
            actor = InstantiateExtensions.Instantiate(prototype, this, m_HeroManager, m_EnemyManager, parent);
            actor.transform.position = position;
            actor.transform.localScale = Vector3.one * scale;
            actor.InitializeActorAtLevel(initialLevel);
            return true;
        }
        catch (Exception exception)
        {
            if (actor != null)
                DiscardActor(actor);
            actor = null;
            Debug.LogWarning($"Cannot spawn {prefab.name}: {exception.GetBaseException().Message}", prefab);
            return false;
        }
    }

    internal static void DiscardActor(Actor actor)
    {
        actor.RetireCombat();
        actor.gameObject.SetActive(false);
        Destroy(actor.gameObject);
    }

    internal static bool HasSpawnSlots(List<Transform> slots, Transform parent, int count)
    {
        if (parent == null || !parent.gameObject.activeInHierarchy || slots == null || slots.Count < count)
            return false;
        for (int index = 0; index < count; index++)
            if (slots[index] == null)
                return false;
        return true;
    }

    public void InitializeGameManager()
    {
        if (CurrentGameState != GameState.Intro || !InitializeManagers())
            return;

        RequestGameStateChange(GameState.Menu);
        // wait for first recruit to start game
        SubscribeForGameStart();

    }

    public void StartGame(Hero _)
    {
        if (IsValidTransition(CurrentGameState, GameState.Fight))
        {
            m_EnemyManager.ResetEnemies();

            EnemyWave enemyWave = m_LevelManager.InitializeLevel();
            Guid encounter = ScheduleWave(enemyWave, 0f);

            heroRecruitedSubscription?.Dispose();
            heroRecruitedSubscription = null;
            heroPartyWipedSubscription = RuntimeEvents.HeroPartyWiped.Subscribe(GameOver);
            enemyPartyWipedSubscription = RuntimeEvents.EnemyPartyWiped.Subscribe(WaveCompleted);
            RequestGameStateChange(GameState.Fight);
            if (CurrentGameState == GameState.Fight && (pendingEncounter == encounter || activeEncounter == encounter))
                RuntimeEvents.GameStarted.PublishSafely(Unit.Value, Debug.LogException);
        }
        else
        {
            Logging.Instance.Log($"Invalid state transition from {CurrentGameState} to {GameState.Fight}");
            return;
        }
    }

    public void GameOver(Unit _)
    {
        if (!IsValidTransition(CurrentGameState, GameState.Defeat))
            return;

        CancelWaveCountdown();
        RequestGameStateChange(GameState.Defeat);
        if (CurrentGameState == GameState.Defeat)
        {
            RuntimeEvents.GameOver.PublishSafely(Unit.Value, Debug.LogException);
            if (CurrentGameState == GameState.Defeat)
                ResetGame();
        }
    }

    public bool TryLevelUp(Hero hero) => m_EconomyManager.TryLevelUp(hero);

    private void WaveCompleted(Guid encounter)
    {
        if (encounter == Guid.Empty || encounter != activeEncounter ||
            CurrentGameState != GameState.Fight || waitingForNextWave)
            return;

        SetPartyResting(true);
        if (activeEncounter != encounter || CurrentGameState != GameState.Fight)
            return;
        RequestGameStateChange(GameState.Victory);
        if (activeEncounter != encounter || CurrentGameState != GameState.Victory)
            return;

        activeEncounter = Guid.Empty;
        ProgressionResult result = m_LevelManager.CompleteEncounter();
        LevelSO completedLevel = m_LevelManager.zones[result.CompletedEncounter.Zone].levels[result.CompletedEncounter.Level];
        switch (result.Step)
        {
            case ProgressionStep.OrdinaryWave:
                ScheduleWave(m_LevelManager.GetCurrentWave(), progressionDelays.betweenWaves);
                RuntimeEvents.WaveCompleted.PublishSafely(completedLevel, Debug.LogException);
                break;
            case ProgressionStep.BossWave:
                Guid bossEncounter = ScheduleWave(m_LevelManager.GetCurrentWave(), progressionDelays.beforeBoss);
                RuntimeEvents.WaveCompleted.PublishSafely(completedLevel, Debug.LogException);
                if (pendingEncounter == bossEncounter && CurrentGameState == GameState.Victory)
                    RuntimeEvents.BossSpawned.PublishSafely(completedLevel, Debug.LogException);
                break;
            case ProgressionStep.LevelCompleted:
                CompleteLevel(completedLevel, false);
                break;
            case ProgressionStep.ZoneCompleted:
                CompleteLevel(completedLevel, true);
                break;
            case ProgressionStep.CycleCompleted:
                Logging.Instance.Log($"Campaign completed. Starting NG+ {m_LevelManager.NewGamePlusCycle}.");
                CompleteLevel(completedLevel, true);
                break;
        }
    }

    void CompleteLevel(LevelSO completedLevel, bool zoneCompleted)
    {
        Guid nextEncounter = ScheduleWave(m_LevelManager.GetCurrentWave(),
            zoneCompleted ? progressionDelays.betweenZones : progressionDelays.betweenLevels);
        RuntimeEvents.BossDefeated.PublishSafely(completedLevel, Debug.LogException);
        RuntimeEvents.LevelCompleted.PublishSafely(completedLevel, Debug.LogException);
        if (zoneCompleted)
            RuntimeEvents.ZoneCompleted.PublishSafely(Unit.Value, Debug.LogException);
        if (pendingEncounter == nextEncounter && CurrentGameState == GameState.Victory)
            RequestGameStateChange(GameState.Resting);
    }

    public void LevelCompleted(object parameter)
    {
        Logging.Instance.Log("LevelCompleted is now driven by WaveCompleted.", LoggingLevel.Verbose);
    }

    public void ZoneCompleted(object parameter)
    {
        Logging.Instance.Log("ZoneCompleted is now driven by WaveCompleted.", LoggingLevel.Verbose);
    }

    public void ResetGame()
    {
        if (!IsValidTransition(CurrentGameState, GameState.Menu))
            return;

        CancelWaveCountdown();
        if (!IsValidTransition(CurrentGameState, GameState.Menu))
            return;
        heroPartyWipedSubscription?.Dispose();
        heroPartyWipedSubscription = null;
        enemyPartyWipedSubscription?.Dispose();
        enemyPartyWipedSubscription = null;
        m_LevelManager.ResetToCheckpoint();     // keep zone, reset level to last checkpoint / first level in zone
        m_EnemyManager.ResetEnemies();
        RequestGameStateChange(GameState.Menu);
        if (CurrentGameState == GameState.Menu)
            SubscribeForGameStart();
    }

    private void OnDestroy()
    {
        heroRecruitedSubscription?.Dispose();
        heroPartyWipedSubscription?.Dispose();
        enemyPartyWipedSubscription?.Dispose();
    }

    public void RequestGameStateChange (GameState newState)
    {
        // check if state transition is allowed
        if (!IsValidTransition(CurrentGameState, newState))
        {
            Logging.Instance.Log($"Invalid state transition from {CurrentGameState} to {newState}", LoggingLevel.Warning);
            return;
        }

        CurrentGameState = newState;
        RuntimeEvents.GameStateChanged.PublishSafely(newState, Debug.LogException);
        Logging.Instance.Log($"Game state changed to {newState}");
    }

    public bool IsValidTransition(GameState currentState, GameState newState)
    {
        // check if state transition is allowed
        switch (currentState)
        {
            case GameState.Intro:
                return newState == GameState.Menu;
            case GameState.Menu:
                return newState == GameState.Fight;
            case GameState.Fight:
                return newState == GameState.Defeat || newState == GameState.Victory;
            case GameState.Defeat:
                return newState == GameState.Menu || newState == GameState.Resting;
            case GameState.Victory:
                return newState == GameState.Menu || newState == GameState.Fight ||
                    newState == GameState.Resting || newState == GameState.Defeat;
            case GameState.Resting:
                return newState == GameState.Menu || newState == GameState.Fight || newState == GameState.Defeat;
        }

        return false;
    }

    void SubscribeForGameStart()
    {
        heroRecruitedSubscription?.Dispose();
        heroRecruitedSubscription = RuntimeEvents.HeroRecruited.Subscribe(StartGame);
    }
}

[Serializable]
public sealed class ProgressionPresentationDelays
{
    [Min(0f)] public float betweenWaves = 2f;
    [Min(0f)] public float beforeBoss = 2f;
    [Min(0f)] public float betweenLevels = 5f;
    [Min(0f)] public float betweenZones = 5f;
}

public enum GameState
{
    Intro,      // when application starts, before input is allowed
    Menu,       // application loaded, waiting for user input to start game
    Fight,      // game is in progress, there are heroes and enemies on the field
    Defeat,     // all heroes are dead, game over
    Victory,    // all enemies are dead, level completed
    Resting,    // between zones, heroes can rest and recover, and the player can itemize in a relaxed state
}
}
