using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OverlayHeroes.Core;
using OverlayHeroes.Progression;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

internal sealed class CampaignGameMode : IGameMode
{
    readonly LevelManager m_LevelManager;
    readonly HeroManager m_HeroManager;
    readonly EnemyManager m_EnemyManager;
    readonly EconomyManager economy;
    readonly ProgressionPresentationDelays progressionDelays;
    readonly CampaignCheckpoint checkpoint;
    readonly GameModeModuleAsset moduleAsset;
    readonly bool chaos;
    IGameModeModule module;
    bool loadingSave;
    string dialogueRunId;
    CampaignSaveDto savedProgression;
    IGameModeHost host;
    bool running;
    internal CampaignInventory Inventory { get; }
    GameState CurrentGameState => host.CurrentGameState;

    internal CampaignGameMode(LevelManager levels, HeroManager heroes, EnemyManager enemies,
        EconomyManager economy, ProgressionPresentationDelays delays, CampaignCheckpoint checkpoint = null,
        GameModeModuleAsset moduleAsset = null, bool chaos = false)
    {
        m_LevelManager = levels;
        m_HeroManager = heroes;
        m_EnemyManager = enemies;
        this.economy = economy;
        progressionDelays = delays;
        this.checkpoint = checkpoint ?? new CampaignCheckpoint();
        this.moduleAsset = moduleAsset;
        this.chaos = chaos;
        Inventory = new CampaignInventory(
            heroClass => m_HeroManager?.GetHeroParty()?.Any(hero =>
                hero != null && hero.IsAlive && hero.GetHeroData()?.HeroClass == heroClass) == true,
            amount => this.economy.CreditEssence(amount),
            () => running);
    }

    public void Start(IGameModeHost host)
    {
        this.host = host;
        SetDialogueRun(Guid.NewGuid().ToString("N"));
        if (m_LevelManager != null && m_LevelManager.zones.Count > 0)
            m_LevelManager.RestartCampaign(chaos);
        running = true;
        module = moduleAsset != null ? moduleAsset.Create(m_EnemyManager, IsCombatActive) : null;
    }

    public void Stop(bool restarting)
    {
        running = false;
        module?.Dispose();
        module = null;
        bool hadEncounter = encounterLifetime != EncounterLifetime.Cancelled;
        CancelWaveCountdown();
        m_HeroManager?.CancelPendingCasts();
        if (restarting && EncounterLog.Active)
            EncounterLog.Begin();
        else if (hadEncounter)
            EncounterLog.End("The run ended.");
        if (m_EnemyManager != null && m_EnemyManager.m_Enemies != null)
            m_EnemyManager.ResetEnemies();
    }

    void RequestGameStateChange(GameState state) => host.RequestGameStateChange(this, state);

    public bool CanReset()
    {
        return CurrentGameState == GameState.Fight &&
            (encounterLifetime == EncounterLifetime.Preparing || encounterLifetime == EncounterLifetime.Spawning ||
                (m_EnemyManager != null && m_EnemyManager.IsAwaitingWipe(activeEncounter))) ||
            IsValidTransition(CurrentGameState, GameState.Menu);
    }

    public int? GetRecruitmentCost(GameObject prefab)
    {
        if (loadingSave)
            return null;
        if (StartsNewPartyOnRecruit ||
            prefab == null || !prefab.TryGetComponent(out Hero hero))
            return 0;

        HeroData data = hero.GetHeroData();
        IReadOnlyList<Hero> party = m_HeroManager.GetHeroParty();
        if (data == null || party.Count == 0)
            return 0;
        if (party.Any(member => member != null && member.IsAlive && member.GetHeroData()?.HeroClass == data.HeroClass))
            return null;
        return Mathf.Max(0, data.recruitmentEssenceCost);
    }

    public void AutoLevelHeroes()
    {
        if (m_HeroManager.Leveling != LevelingMethod.Automatic || economy == null)
            return;

        Hero next = null;
        foreach (Hero hero in m_HeroManager.GetHeroParty())
            if (hero.CanLevelUp && !hero.IsAscending &&
                (next == null || hero.currentLevel.Value < next.currentLevel.Value))
                next = hero;

        if (next != null && economy.Essence.Value - next.requiredEssence >= RecruitmentReserve())
            economy.TryLevelUp(next);
    }

    int RecruitmentReserve()
    {
        if (m_HeroManager.GetHeroParty().Count >= m_HeroManager.MaxPartySize)
            return 0;

        var recruits = (m_HeroManager.RecruitCatalog ?? RuntimeAssets.Catalog?.recruits)?.HeroPrefabs;
        int? cheapest = null;
        if (recruits != null)
            foreach (GameObject prefab in recruits)
                if (prefab != null && prefab.activeSelf && prefab.TryGetComponent(out Hero hero) &&
                    hero.enabled && hero.GetHeroData() != null && GetRecruitmentCost(prefab) is int cost)
                    cheapest = Mathf.Min(cheapest ?? int.MaxValue, cost);

        return cheapest ?? 0;
    }

    public void AwardEnemyDefeat(Enemy enemy, DamageInfo damage)
    {
        DialogueCoordinatorService.RecordEnemyDefeat(enemy.GetEnemyData().EnemyClass,
            dialogueRunId, m_HeroManager.GetHeroParty());
        if (damage?.Attacker is Hero hero && hero.CombatantState != null && damage.Target == enemy)
            economy?.AwardEnemyDefeat(enemy, hero);
    }

    public bool PlayHeroQuip(DialogueTrigger trigger, Hero hero) =>
        m_HeroManager?.DialogueCoordinator?.Play(
            m_LevelManager != null && m_LevelManager.zones.Count > 0 ? m_LevelManager.GetCurrentLevel() : null,
            trigger, m_LevelManager?.NewGamePlusCycle ?? 0, triggerHero: hero) == true;

    bool waitingForNextWave;
    enum EncounterLifetime { Cancelled, Preparing, Spawning, Active, Completed }
    EncounterLifetime encounterLifetime;
    bool IsCombatActive() => running && CurrentGameState == GameState.Fight &&
        encounterLifetime == EncounterLifetime.Active && !m_HeroManager.IsDialogueActive;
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

    public bool IsEncounterResting => waitingForNextWave;
    public bool CanCommitWave(Guid encounter) => encounter != Guid.Empty && encounter == pendingEncounter &&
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

    public void Tick(float elapsed)
    {
        module?.Tick();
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

    bool CanStartRun => running && CurrentGameState == GameState.Menu &&
        encounterLifetime == EncounterLifetime.Cancelled;

    public bool StartsNewPartyOnRecruit => CanStartRun && !loadingSave;

    public bool CanLoadGame => CanStartRun && !loadingSave && checkpoint.TryRead(out _, out _, out _);

    public bool TryLoadGame()
    {
        if (!CanStartRun || loadingSave || !checkpoint.TryRead(out var save, out var essence, out var earned))
            return false;

        CampaignProgression progression;
        try
        {
            progression = m_LevelManager.ReadCampaign(save.progression);
        }
        catch (Exception exception) when (exception is ArgumentException || exception is NotSupportedException)
        {
            Debug.LogWarning($"Campaign checkpoint could not be loaded. {exception.Message}");
            return false;
        }

        loadingSave = true;
        try
        {
            if (!m_HeroManager.TryRestoreParty(save.heroes, () => CanStartRun))
                return false;
            m_LevelManager.SetCampaign(progression, save.progression.chaosSeed);
            Inventory.Restore(save.inventory);
            economy.RestoreEssence(essence, earned);
            if (!CanStartRun)
                return false;
            SetDialogueRun(string.IsNullOrEmpty(save.dialogueRunId) ? dialogueRunId : save.dialogueRunId);
            savedProgression = save.progression;
            BeginRun();
            return true;
        }
        finally
        {
            loadingSave = false;
        }
    }

    void SetDialogueRun(string id)
    {
        dialogueRunId = id;
        if (m_HeroManager?.DialogueCoordinator != null)
            m_HeroManager.DialogueCoordinator.RunId = id;
    }

    public void StartGame(Hero _)
    {
        if (CanStartRun && !loadingSave)
            BeginRun();
        else
            Logging.Instance.Log($"Invalid state transition from {CurrentGameState} to {GameState.Fight}");
    }

    public void RecruitmentCommitted(Hero hero)
    {
        if (!running || !m_HeroManager.GetHeroParty().Contains(hero))
            return;

        if (!StartsNewPartyOnRecruit)
        {
            Inventory.RosterChanged();
            SaveParty();
            return;
        }

        Inventory.Restore(null);
        economy.RestoreEssence(0, 0);
        if (!CanStartRun)
            return;
        savedProgression = m_LevelManager.CaptureCampaignCheckpoint();
        SaveParty();
        BeginRun();
    }

    public void HeroLevelCommitted() => SaveParty();

    void BeginRun()
    {
        if (!EncounterLog.Active)
            EncounterLog.Begin();
        m_EnemyManager.ResetEnemies();
        if (!CanStartRun)
            return;

        Guid encounter = ScheduleWave(m_LevelManager.GetCurrentWave(), progressionDelays.openingWave);
        RequestGameStateChange(GameState.Fight);
        if (CurrentGameState == GameState.Fight && (pendingEncounter == encounter || activeEncounter == encounter))
            RuntimeEvents.GameStarted.PublishSafely(Unit.Value, Debug.LogException);
    }

    internal bool SaveBeforeSwitch()
    {
        if (!running || CurrentGameState == GameState.Menu)
            return true;

        savedProgression = m_LevelManager.CaptureCampaignCheckpoint();
        return SaveParty();
    }

    bool SaveParty()
    {
        if (!running || savedProgression == null)
            return true;

        HeroSave[] party = m_HeroManager.GetHeroParty().Where(hero => hero != null && hero.IsAlive)
            .Select(hero => new HeroSave
            {
                heroClass = hero.GetHeroData().HeroClass,
                level = hero.currentLevel.Value,
                attributes = hero.GetAttributes()
            }).ToArray();
        if (party.Length == 0)
            return true;

        return checkpoint.Save(new CampaignRunSave
        {
            version = CampaignRunSave.CurrentVersion,
            dialogueRunId = dialogueRunId,
            progression = savedProgression,
            heroes = party,
            inventory = Inventory.Capture(),
            essence = economy.Essence.Value.ToString(CultureInfo.InvariantCulture),
            essenceEarned = economy.EssenceEarned.ToString(CultureInfo.InvariantCulture)
        });
    }

    public void PartyWiped()
    {
        if (!running || !IsValidTransition(CurrentGameState, GameState.Defeat))
            return;

        CancelWaveCountdown();
        RequestGameStateChange(GameState.Defeat);
        if (running && CurrentGameState == GameState.Defeat)
        {
            EncounterLog.End("The party was defeated.");
            RuntimeEvents.GameOver.PublishSafely(Unit.Value, Debug.LogException);
            if (running && CurrentGameState == GameState.Defeat)
                host.RequestRestart(this);
        }
    }

    public void WaveCompleted(Guid encounter)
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
        ZoneSO completedZone = m_LevelManager.CurrentCampaignZone;
        ProgressionResult result = m_LevelManager.CompleteEncounter();
        if (completedZone != null && (result.Step is ProgressionStep.ZoneCompleted or ProgressionStep.CycleCompleted))
            DialogueCoordinatorService.RecordZoneCompletion(completedZone, dialogueRunId,
                m_HeroManager.GetHeroParty());
        if (savedProgression != null)
        {
            savedProgression = m_LevelManager.CaptureCampaignCheckpoint();
            SaveParty();
        }
        ScheduleFollowingWave(result, completedLevel, true, reward);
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
        ScheduleFollowingWave(result, level, false);
    }

    private void ScheduleFollowingWave(ProgressionResult result, LevelSO completedLevel, bool defeated,
        WaveRewardQuality reward = WaveRewardQuality.None)
    {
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
        if (result.CompletedEncounter.Phase == EncounterPhase.BossWave)
            RuntimeEvents.BossDefeated.PublishSafely(completedLevel, Debug.LogException);
        else
            RuntimeEvents.WaveCompleted.PublishSafely(completedLevel, Debug.LogException);
        if (pendingEncounter != nextEncounter)
            return;
        RuntimeEvents.LevelCompleted.PublishSafely(completedLevel, Debug.LogException);
        if (zoneCompleted && pendingEncounter == nextEncounter)
            RuntimeEvents.ZoneCompleted.PublishSafely(Unit.Value, Debug.LogException);
    }

    public bool IsValidTransition(GameState currentState, GameState newState)
    {
        switch (currentState)
        {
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

}
}
