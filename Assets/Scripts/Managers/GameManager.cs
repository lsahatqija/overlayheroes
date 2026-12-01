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
    enum EncounterLifetime { Cancelled, Preparing, Spawning, Active, Completed }
    EncounterLifetime encounterLifetime;
    EnemyWave pendingWave;
    Guid pendingEncounter;
    Guid activeEncounter;
    float waveSecondsRemaining;

    [SerializeField] public int maxHeroesInParty = 4;
    [SerializeField] public int maxEnemiesInParty = 4;
    [SerializeField] ProgressionPresentationDelays progressionDelays = new ProgressionPresentationDelays();

    public int currentLevel = 1;

    public GameState CurrentGameState { get; private set; } = GameState.Intro;
    internal bool IsEncounterResting => waitingForNextWave ||
        CurrentGameState == GameState.Victory || CurrentGameState == GameState.Resting;
    internal bool CanCommitWave(Guid encounter) => encounter != Guid.Empty && encounter == pendingEncounter &&
        encounterLifetime == EncounterLifetime.Spawning &&
        (CurrentGameState == GameState.Fight || CurrentGameState == GameState.Victory ||
                           CurrentGameState == GameState.Resting);

    private void ActivateWave(Guid encounter)
    {
        if (!CanCommitWave(encounter))
            return;

        pendingEncounter = Guid.Empty;
        activeEncounter = encounter;
        encounterLifetime = EncounterLifetime.Active;
        bool wasResting = waitingForNextWave;
        if (wasResting)
            SetPartyResting(false);
        if (activeEncounter == encounter && (CurrentGameState == GameState.Victory || CurrentGameState == GameState.Resting))
            RequestGameStateChange(GameState.Fight);
        if (activeEncounter == encounter && CurrentGameState == GameState.Fight)
        {
            EncounterLog.Spawn(m_LevelManager, m_EnemyManager.GetEnemyList());
            m_EnemyManager.PublishSpawned();
        }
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
        if (encounterLifetime != EncounterLifetime.Preparing || m_HeroManager.IsDialogueActive)
            return;

        waveSecondsRemaining -= elapsed;
        if (waveSecondsRemaining > 0f)
            return;

        EnemyWave wave = pendingWave;
        Guid encounter = pendingEncounter;
        pendingWave = null;
        encounterLifetime = EncounterLifetime.Spawning;
        if (!CanCommitWave(encounter))
        {
            CancelWaveCountdown();
            return;
        }

        if (wave != null && m_EnemyManager.TrySpawnWave(wave, encounter))
            ActivateWave(encounter);
        else if (CanCommitWave(encounter))
            SkipFailedWave(wave, encounter);
    }

    private Guid ScheduleWave(EnemyWave wave, float delay)
    {
        pendingWave = wave;
        pendingEncounter = Guid.NewGuid();
        waveSecondsRemaining = Mathf.Max(0f, delay);
        encounterLifetime = EncounterLifetime.Preparing;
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
        encounterLifetime = EncounterLifetime.Cancelled;
        waveSecondsRemaining = 0f;
        if (waitingForNextWave)
            SetPartyResting(false);
    }

    private void OnEnable()
    {
        if (CurrentGameState == GameState.Menu)
            SubscribeForGameStart();
    }

    private void OnDisable()
    {
        bool hadEncounter = encounterLifetime != EncounterLifetime.Cancelled;
        CancelWaveCountdown();
        DisposeSubscriptions();
        if (hadEncounter)
        {
            EncounterLog.End("The run ended.");
            if (m_LevelManager != null)
                m_LevelManager.ResetToCheckpoint();
            if (m_EnemyManager != null && m_EnemyManager.m_Enemies != null)
                m_EnemyManager.ResetEnemies();
            CurrentGameState = GameState.Menu;
        }
    }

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

        EncounterLog.Begin();
        RequestGameStateChange(GameState.Menu);
        // wait for first recruit to start game
        SubscribeForGameStart();

    }

    public void StartGame(Hero _)
    {
        if (CurrentGameState == GameState.Menu && encounterLifetime == EncounterLifetime.Cancelled)
        {
            if (!EncounterLog.Active)
                EncounterLog.Begin();
            m_EnemyManager.ResetEnemies();

            EnemyWave enemyWave = m_LevelManager.InitializeLevel();
            Guid encounter = ScheduleWave(enemyWave, progressionDelays.openingWave);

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
            EncounterLog.End("The party was defeated.");
            RuntimeEvents.GameOver.PublishSafely(Unit.Value, Debug.LogException);
            if (CurrentGameState == GameState.Defeat)
                ResetGame();
        }
    }

    public bool TryLevelUp(Hero hero) => m_EconomyManager.TryLevelUp(hero);

    private void WaveCompleted(Guid encounter)
    {
        if (encounter == Guid.Empty || encounter != activeEncounter || encounterLifetime != EncounterLifetime.Active ||
            CurrentGameState != GameState.Fight || waitingForNextWave)
            return;

        SetPartyResting(true);
        if (activeEncounter != encounter || CurrentGameState != GameState.Fight)
            return;
        RequestGameStateChange(GameState.Victory);
        if (activeEncounter != encounter || CurrentGameState != GameState.Victory)
            return;

        activeEncounter = Guid.Empty;
        encounterLifetime = EncounterLifetime.Completed;
        EncounterLog.Add(EncounterEvent.Progress, m_LevelManager.inBossWave
            ? "Boss encounter cleared." : $"Wave {m_LevelManager.curWaveInLevel + 1} cleared.");
        EncounterLog.Add(EncounterEvent.Progress, "The party is resting.");
        ProgressionResult result = m_LevelManager.CompleteEncounter();
        ScheduleFollowingWave(result, true);
    }

    private void SkipFailedWave(EnemyWave wave, Guid encounter)
    {
        LevelSO level = m_LevelManager.GetCurrentLevel();
        if (wave != null)
            Debug.LogWarning($"{level.name}: {wave.AuthoredLabel} failed to spawn any ready enemies and was skipped.", level);

        if (!waitingForNextWave)
            SetPartyResting(true);
        if (!CanCommitWave(encounter))
            return;

        ProgressionResult result = m_LevelManager.SkipFailedWave(wave);
        ScheduleFollowingWave(result, false);
    }

    private void ScheduleFollowingWave(ProgressionResult result, bool defeated)
    {
        LevelSO completedLevel = m_LevelManager.zones[result.CompletedEncounter.Zone].levels[result.CompletedEncounter.Level];
        switch (result.Step)
        {
            case ProgressionStep.OrdinaryWave:
                ScheduleWave(m_LevelManager.GetCurrentWave(), progressionDelays.betweenWaves);
                if (defeated)
                    RuntimeEvents.WaveCompleted.PublishSafely(completedLevel, Debug.LogException);
                break;
            case ProgressionStep.BossWave:
                EnemyWave boss = m_LevelManager.GetCurrentWave();
                Guid bossEncounter = ScheduleWave(boss, progressionDelays.beforeBoss);
                if (defeated)
                    RuntimeEvents.WaveCompleted.PublishSafely(completedLevel, Debug.LogException);
                if (boss != null && pendingEncounter == bossEncounter)
                    RuntimeEvents.BossSpawned.PublishSafely(completedLevel, Debug.LogException);
                break;
            case ProgressionStep.LevelCompleted:
                ScheduleNextLevel(completedLevel, false, defeated);
                break;
            case ProgressionStep.ZoneCompleted:
                ScheduleNextLevel(completedLevel, true, defeated);
                break;
            case ProgressionStep.CycleCompleted:
                if (defeated)
                {
                    EncounterLog.Add(EncounterEvent.Progress, $"Campaign completed. Starting NG+ {m_LevelManager.NewGamePlusCycle}.");
                    Logging.Instance.Log($"Campaign completed. Starting NG+ {m_LevelManager.NewGamePlusCycle}.");
                }
                ScheduleNextLevel(completedLevel, true, defeated);
                break;
        }
    }

    void ScheduleNextLevel(LevelSO completedLevel, bool zoneCompleted, bool defeated)
    {
        Guid nextEncounter = ScheduleWave(m_LevelManager.GetCurrentWave(),
            zoneCompleted ? progressionDelays.betweenZones : progressionDelays.betweenLevels);
        if (defeated)
        {
            EncounterLog.Add(EncounterEvent.Progress, $"{EncounterLogEntry.Safe(completedLevel.LevelName)} cleared.");
            if (zoneCompleted)
                EncounterLog.Add(EncounterEvent.Progress, "Zone cleared.");
            RuntimeEvents.BossDefeated.PublishSafely(completedLevel, Debug.LogException);
            RuntimeEvents.LevelCompleted.PublishSafely(completedLevel, Debug.LogException);
            if (zoneCompleted)
                RuntimeEvents.ZoneCompleted.PublishSafely(Unit.Value, Debug.LogException);
        }
        if (pendingEncounter == nextEncounter &&
            (CurrentGameState == GameState.Victory || (!defeated && CurrentGameState == GameState.Fight)))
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
        bool resettingPendingWave = CurrentGameState == GameState.Fight &&
            (encounterLifetime == EncounterLifetime.Preparing || encounterLifetime == EncounterLifetime.Spawning);
        if (CurrentGameState == GameState.Intro ||
            (!resettingPendingWave && !IsValidTransition(CurrentGameState, GameState.Menu)))
            return;

        CancelWaveCountdown();
        if (!resettingPendingWave && !IsValidTransition(CurrentGameState, GameState.Menu))
            return;
        DisposeSubscriptions();
        if (EncounterLog.Active)
            EncounterLog.Begin();
        m_LevelManager.ResetToCheckpoint();     // keep zone, reset level to last checkpoint / first level in zone
        m_EnemyManager.ResetEnemies();
        PublishGameState(GameState.Menu);
        if (CurrentGameState == GameState.Menu)
            SubscribeForGameStart();
    }

    private void OnDestroy() => DisposeSubscriptions();

    private void DisposeSubscriptions()
    {
        heroRecruitedSubscription?.Dispose();
        heroPartyWipedSubscription?.Dispose();
        enemyPartyWipedSubscription?.Dispose();
        heroRecruitedSubscription = null;
        heroPartyWipedSubscription = null;
        enemyPartyWipedSubscription = null;
    }

    public void RequestGameStateChange (GameState newState)
    {
        // check if state transition is allowed
        if (!IsValidTransition(CurrentGameState, newState))
        {
            Logging.Instance.Log($"Invalid state transition from {CurrentGameState} to {newState}", LoggingLevel.Warning);
            return;
        }

        PublishGameState(newState);
    }

    private void PublishGameState(GameState newState)
    {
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
                return newState == GameState.Defeat || newState == GameState.Victory ||
                    (newState == GameState.Resting && encounterLifetime == EncounterLifetime.Preparing && waitingForNextWave);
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
    [Min(0f)] public float openingWave = 5f;
    [Min(0f)] public float betweenWaves = 7f;
    [Min(0f)] public float beforeBoss = 7f;
    [Min(0f)] public float betweenLevels = 10f;
    [Min(0f)] public float betweenZones = 10f;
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
