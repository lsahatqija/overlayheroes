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
    bool waitingForNextWave;
    enum EncounterLifetime { Cancelled, Preparing, Spawning, Active, Completed }
    EncounterLifetime encounterLifetime;
    EnemyWave pendingWave;
    Guid pendingEncounter;
    Guid activeEncounter;
    float waveSecondsRemaining;
    WaveRewardQuality activeReward;
    float rewardSecondsRemaining;
    float restDialogueSecondsRemaining;
    LevelSO restDialogueLevel;
    RestDialogueContext restContext;
    public WaveRewardQuality PendingReward { get; private set; }

    [SerializeField] public int maxHeroesInParty = 4;
    [SerializeField] public int maxEnemiesInParty = 4;
    [SerializeField] ProgressionPresentationDelays progressionDelays = new ProgressionPresentationDelays();
    [SerializeField] bool loadCampaignCheckpoint;

    public int currentLevel = 1;

    public GameState CurrentGameState { get; private set; } = GameState.Intro;
    internal bool IsEncounterResting => waitingForNextWave ||
        CurrentGameState == GameState.Victory || CurrentGameState == GameState.Reward || CurrentGameState == GameState.Resting;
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
            LevelSO level = m_LevelManager.GetCurrentLevel();
            if (m_LevelManager.inBossWave)
            {
                m_HeroManager.DialogueCoordinator?.Play(level, DialogueTrigger.BossSpawned,
                    m_LevelManager.NewGamePlusCycle, m_EnemyManager.GetEnemyList());
                RuntimeEvents.BossSpawned.PublishSafely(level, Debug.LogException);
            }
            if (activeEncounter == encounter && CurrentGameState == GameState.Fight)
                m_EnemyManager.PublishSpawned();
        }
    }

    internal EconomyManager Economy => m_EconomyManager;

    internal bool PlayHeroQuip(DialogueTrigger trigger, Hero hero) =>
        m_HeroManager?.DialogueCoordinator?.Play(
            m_LevelManager != null && m_LevelManager.zones.Count > 0 ? m_LevelManager.GetCurrentLevel() : null,
            trigger, m_LevelManager?.NewGamePlusCycle ?? 0, triggerHero: hero) == true;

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

        if (CurrentGameState == GameState.Reward)
        {
            rewardSecondsRemaining -= elapsed;
            if (rewardSecondsRemaining <= 0f)
                BeginRest();
            return;
        }

        if (CurrentGameState == GameState.Resting && restDialogueLevel != null)
        {
            float untilDialogue = restDialogueSecondsRemaining;
            restDialogueSecondsRemaining -= elapsed;
            if (restDialogueSecondsRemaining <= 0f && waveSecondsRemaining >= untilDialogue)
            {
                LevelSO level = restDialogueLevel;
                restDialogueLevel = null;
                Guid encounterAtRest = pendingEncounter;
                m_HeroManager.DialogueCoordinator?.Play(level, DialogueTrigger.Rest, m_LevelManager.NewGamePlusCycle,
                    restAfter: restContext);
                if (pendingEncounter != encounterAtRest)
                    return;
                if (m_HeroManager.IsDialogueActive)
                {
                    waveSecondsRemaining -= untilDialogue;
                    return;
                }
            }
        }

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
        {
            activeReward = wave.RewardQuality;
            ActivateWave(encounter);
        }
        else if (CanCommitWave(encounter))
            SkipFailedWave(wave, encounter);
    }

    public void SkipReward()
    {
        if (CurrentGameState != GameState.Reward || PendingReward == WaveRewardQuality.None)
            return;
        rewardSecondsRemaining = 0f;
        if (!m_HeroManager.IsDialogueActive)
            BeginRest();
    }

    private void BeginRest()
    {
        PendingReward = WaveRewardQuality.None;
        restDialogueSecondsRemaining = Constants.REST_DIALOGUE_SECONDS;
        Guid encounterAtRest = pendingEncounter;
        SetPartyResting(true);
        if (pendingEncounter != encounterAtRest)
            return;
        EncounterLog.Add(EncounterEvent.Progress, "The party is resting.");
        RequestGameStateChange(GameState.Resting);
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
        IReadOnlyList<Hero> party = m_HeroManager != null ? m_HeroManager.GetHeroParty() : null;
        if (party == null)
            return;

        foreach (Hero hero in new List<Hero>(party))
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
        rewardSecondsRemaining = 0f;
        PendingReward = WaveRewardQuality.None;
        restDialogueLevel = null;
        m_HeroManager?.DialogueCoordinator?.Cancel();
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
                CampaignCheckpoint.Restore(m_LevelManager, loadCampaignCheckpoint);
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

        CampaignCheckpoint.Restore(m_LevelManager, loadCampaignCheckpoint);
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

            EnemyWave enemyWave = m_LevelManager.GetCurrentWave();
            Guid encounter = ScheduleWave(enemyWave, progressionDelays.openingWave);

            heroRecruitedSubscription?.Dispose();
            heroRecruitedSubscription = null;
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

    internal void WaveCompleted(Guid encounter)
    {
        if (encounter == Guid.Empty || encounter != activeEncounter || encounterLifetime != EncounterLifetime.Active ||
            CurrentGameState != GameState.Fight || waitingForNextWave)
            return;

        waitingForNextWave = true;
        RequestGameStateChange(GameState.Victory);
        if (activeEncounter != encounter || CurrentGameState != GameState.Victory)
            return;

        activeEncounter = Guid.Empty;
        encounterLifetime = EncounterLifetime.Completed;
        EncounterLog.Add(EncounterEvent.Progress, m_LevelManager.inBossWave
            ? "Boss encounter cleared." : $"Wave {m_LevelManager.curWaveInLevel + 1} cleared.");
        bool bossDefeated = m_LevelManager.inBossWave;
        restContext = bossDefeated ? RestDialogueContext.BossWave : RestDialogueContext.OrdinaryWave;
        LevelSO completedLevel = m_LevelManager.GetCurrentLevel();
        WaveRewardQuality reward = activeReward;
        m_HeroManager.DialogueCoordinator?.RecordCompletedWave();
        if (bossDefeated)
        {
            try
            {
                m_HeroManager.DialogueCoordinator?.Play(completedLevel, DialogueTrigger.BossDefeated, m_LevelManager.NewGamePlusCycle);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
        if (CurrentGameState != GameState.Victory || encounterLifetime != EncounterLifetime.Completed)
            return;
        ProgressionResult result = m_LevelManager.CompleteEncounter();
        if (loadCampaignCheckpoint)
            CampaignCheckpoint.Save(m_LevelManager);
        ScheduleFollowingWave(result, true, reward);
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

    private void ScheduleFollowingWave(ProgressionResult result, bool defeated,
        WaveRewardQuality reward = WaveRewardQuality.None)
    {
        LevelSO completedLevel = m_LevelManager.zones[result.CompletedEncounter.Zone].levels[result.CompletedEncounter.Level];
        bool zoneCompleted = result.Step == ProgressionStep.ZoneCompleted || result.Step == ProgressionStep.CycleCompleted;
        bool levelCompleted = zoneCompleted || result.Step == ProgressionStep.LevelCompleted;
        float delay = result.Step switch
        {
            ProgressionStep.BossWave => progressionDelays.beforeBoss,
            ProgressionStep.LevelCompleted => progressionDelays.betweenLevels,
            ProgressionStep.ZoneCompleted or ProgressionStep.CycleCompleted => progressionDelays.betweenZones,
            _ => progressionDelays.betweenWaves
        };
        Guid nextEncounter = ScheduleWave(m_LevelManager.GetCurrentWave(), delay);
        if (!defeated)
        {
            restDialogueLevel = null;
            BeginRest();
            return;
        }

        restDialogueLevel = completedLevel;
        PendingReward = reward;
        rewardSecondsRemaining = reward == WaveRewardQuality.None ? Constants.EMPTY_REWARD_SECONDS : Constants.REWARD_SECONDS;
        RequestGameStateChange(GameState.Reward);
        if (pendingEncounter != nextEncounter)
            return;

        if (!levelCompleted)
        {
            RuntimeEvents.WaveCompleted.PublishSafely(completedLevel, Debug.LogException);
            return;
        }

        if (result.Step == ProgressionStep.CycleCompleted)
        {
            EncounterLog.Add(EncounterEvent.Progress, $"Campaign completed. Starting NG+ {m_LevelManager.NewGamePlusCycle}.");
            Logging.Instance.Log($"Campaign completed. Starting NG+ {m_LevelManager.NewGamePlusCycle}.");
        }
        EncounterLog.Add(EncounterEvent.Progress, $"{EncounterLogEntry.Safe(completedLevel.LevelName)} cleared.");
        if (zoneCompleted)
            EncounterLog.Add(EncounterEvent.Progress, "Zone cleared.");
        RuntimeEvents.BossDefeated.PublishSafely(completedLevel, Debug.LogException);
        RuntimeEvents.LevelCompleted.PublishSafely(completedLevel, Debug.LogException);
        if (zoneCompleted)
            RuntimeEvents.ZoneCompleted.PublishSafely(Unit.Value, Debug.LogException);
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
            (encounterLifetime == EncounterLifetime.Preparing || encounterLifetime == EncounterLifetime.Spawning ||
                (m_EnemyManager != null && m_EnemyManager.IsAwaitingWipe(activeEncounter)));
        if (CurrentGameState == GameState.Intro ||
            (!resettingPendingWave && !IsValidTransition(CurrentGameState, GameState.Menu)))
            return;

        CancelWaveCountdown();
        if (!resettingPendingWave && !IsValidTransition(CurrentGameState, GameState.Menu))
            return;
        DisposeSubscriptions();
        if (EncounterLog.Active)
            EncounterLog.Begin();
        CampaignCheckpoint.Restore(m_LevelManager, loadCampaignCheckpoint);
        m_EnemyManager.ResetEnemies();
        PublishGameState(GameState.Menu);
        if (CurrentGameState == GameState.Menu)
            SubscribeForGameStart();
    }

    private void OnDestroy() => DisposeSubscriptions();

    private void DisposeSubscriptions()
    {
        heroRecruitedSubscription?.Dispose();
        heroRecruitedSubscription = null;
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
                    newState == GameState.Reward || newState == GameState.Resting || newState == GameState.Defeat;
            case GameState.Reward:
                return newState == GameState.Resting || newState == GameState.Menu || newState == GameState.Defeat;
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
    Resting,
    Reward,
}
}
