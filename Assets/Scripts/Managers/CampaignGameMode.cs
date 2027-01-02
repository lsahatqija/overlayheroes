using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OverlayHeroes.Core;
using OverlayHeroes.Combat;
using OverlayHeroes.Loadouts;
using BigInteger = System.Numerics.BigInteger;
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
    readonly CombatItemDrops itemDrops;
    readonly List<RolledItem> combatDrops = new List<RolledItem>();
    readonly List<RolledItem> earnedItems = new List<RolledItem>();
    readonly List<RolledItem> waveItems = new List<RolledItem>();
    readonly HashSet<string> uniqueOccurrences = new HashSet<string>(StringComparer.Ordinal);
    readonly Dictionary<string, HeroMilestoneProgress> heroMilestones = new Dictionary<string, HeroMilestoneProgress>();
    string bossUniqueTemplateId;
    internal const int DryWavesBeforeGuaranteedDrop = 3;
    int highestDefeatedLevel;
    EnemyDropInput? lastDefeatedEnemy;
    int consecutiveDryWaves;
    bool rewardTimerCancelled;
    bool resolvingRewards;
    internal const float RewardDuration = 10f;
    internal IReadOnlyList<RolledItem> WaveItems => waveItems;
    internal bool ShowsWaveRewards => CurrentGameState == GameState.Reward && !m_HeroManager.IsDialogueActive;
    internal float RewardTimeRemaining => rewardTimerCancelled ? 0f : rewardSecondsRemaining;
    internal Guid RewardWindowId { get; private set; }
    internal bool RewardSaveFailed { get; private set; }
    IGameModeModule module;
    bool loadingSave;
    string dialogueRunId;
    CampaignSaveDto savedProgression;
    HeroSave[] lastSavedParty;
    IGameModeHost host;
    bool running;
    GameManager tarotHost;
    IDisposable tarotDamageSubscription;
    IDisposable tarotHealSubscription;
    IDisposable tarotStatusSubscription;
    TarotWaveClear tarotWave;
    Hero[] startingTarotHeroes = Array.Empty<Hero>();
    readonly HashSet<HeroClass> pendingTarotRecruitments = new HashSet<HeroClass>();
    int pendingTarotHeroLevel;
    readonly List<TarotWaveClear> pendingTarotClears = new List<TarotWaveClear>();
    IReadOnlyList<TarotDefinition> trackedTarot = Array.Empty<TarotDefinition>();
    internal CampaignInventory Inventory { get; }
    GameState CurrentGameState => host.CurrentGameState;

    internal CampaignGameMode(LevelManager levels, HeroManager heroes, EnemyManager enemies,
        EconomyManager economy, ProgressionPresentationDelays delays, CampaignCheckpoint checkpoint = null,
        GameModeModuleAsset moduleAsset = null, bool chaos = false, CombatItemDrops itemDrops = null)
    {
        m_LevelManager = levels;
        m_HeroManager = heroes;
        m_EnemyManager = enemies;
        this.economy = economy;
        progressionDelays = delays;
        this.checkpoint = checkpoint ?? new CampaignCheckpoint();
        this.moduleAsset = moduleAsset;
        this.chaos = chaos;
        this.itemDrops = itemDrops;
        Inventory = new CampaignInventory(
            heroClass => m_HeroManager?.GetHeroParty()?.Any(hero =>
                hero != null && hero.IsAlive && hero.GetHeroData()?.HeroClass == heroClass) == true,
            amount => this.economy.CreditEssence(amount),
            () => running,
            (inventory, credit) => SaveParty(sale: credit, inventoryOverride: inventory));
    }

    public void Start(IGameModeHost host)
    {
        this.host = host;
        tarotHost = host as GameManager;
        trackedTarot = tarotHost?.RankedTarot ?? Array.Empty<TarotDefinition>();
        if (trackedTarot.Count > 0)
        {
            tarotDamageSubscription = CombatEvents.DamageResolved.Subscribe(RecordTarotDamage);
            tarotHealSubscription = CombatEvents.HealingResolved.Subscribe(RecordTarotHealing);
            tarotStatusSubscription = CombatEvents.StatusActivated.Subscribe(RecordTarotStatus);
        }
        SetDialogueRun(Guid.NewGuid().ToString("N"));
        if (m_LevelManager != null && m_LevelManager.zones.Count > 0)
            m_LevelManager.RestartCampaign(chaos);
        running = true;
        module = moduleAsset != null ? moduleAsset.Create(m_EnemyManager, IsCombatActive) : null;
    }

    public void Stop(bool restarting)
    {
        if (HasPendingTarotProgress)
            SaveParty();
        tarotDamageSubscription?.Dispose();
        tarotDamageSubscription = null;
        tarotHealSubscription?.Dispose();
        tarotHealSubscription = null;
        tarotStatusSubscription?.Dispose();
        tarotStatusSubscription = null;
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

    bool HasPendingTarotProgress => pendingTarotClears.Count > 0 ||
        pendingTarotRecruitments.Count > 0 || pendingTarotHeroLevel > 0;

    void RecordTarotDamage(DamageObject damage)
    {
        if (tarotWave == null || !IsCombatActive() || !tarotWave.DamageEvents.Add(damage))
            return;

        if (damage.Attacker is Enemy enemy && IsMilestoneEnemy(enemy) && damage.Target is Hero hero)
        {
            if (damage.Outcome == DamageOutcome.Dodge)
                tarotWave.Dodges++;
            else if (damage.Outcome == DamageOutcome.Hit && damage.DamageAmount > 0f)
            {
                tarotWave.EnemyCriticalHit |= damage.Crit;
                if (damage.DamageType == DamageType.Physical && hero.IsAlive)
                    tarotWave.PhysicalHitsSurvived++;
            }
        }
        else if (damage.Attacker is Hero && damage.Target is Enemy target && IsMilestoneEnemy(target) &&
            damage.Outcome == DamageOutcome.Hit && damage.DamageAmount > 0f)
        {
            tarotWave.RecordHeroHit(damage.DamageType, damage.Crit);
        }
    }

    void RecordTarotHealing(HealInfo heal)
    {
        if (tarotWave != null && IsCombatActive() && m_EnemyManager.GetEnemyList().Count > 0 &&
            heal.Healer is Hero && heal.Target is Hero && heal.Healer != heal.Target && heal.HealAmount > 0f &&
            tarotWave.HealingEvents.Add(heal))
            tarotWave.EffectiveAllyHeals++;
    }

    void RecordTarotStatus(StatusEffectInfo status)
    {
        if (tarotWave != null && IsCombatActive() && status.Caster is Enemy enemy && IsMilestoneEnemy(enemy) &&
            status.Target is Hero && status.EffectType != StatusEffectType.None)
            tarotWave.HarmfulStatuses.Add(status.EffectType);
    }

    internal void RecordTarotHeroDeath()
    {
        if (!IsCombatActive() || m_EnemyManager.GetEnemyList().Count == 0)
            return;
        if (tarotWave != null)
            tarotWave.HeroDied = true;
        tarotHost?.TarotLoadout.OnHeroDefeated();
    }

    void CaptureTarotSurvivors()
    {
        Hero[] survivors = m_HeroManager.GetHeroParty().Where(hero => hero != null && hero.IsAlive).ToArray();
        tarotWave.Survivors = survivors.Length;
        tarotWave.LowestSurvivorHealth = survivors.Length > 0 ? survivors.Min(hero => hero.HealthPercentage()) : 1f;
        tarotWave.AllStartingHeroesSurvived = startingTarotHeroes.Length > 0 &&
            startingTarotHeroes.All(hero => survivors.Contains(hero));
        if (tarotWave.AllStartingHeroesSurvived)
            tarotWave.LowestStartingHeroHealth = startingTarotHeroes.Min(hero => hero.HealthPercentage());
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
        if (m_HeroManager.HasRecruited(data.HeroClass))
            return null;
        return Mathf.Max(0, data.recruitmentEssenceCost);
    }

    public void AutoLevelHeroes()
    {
        if (CurrentGameState == GameState.Reward || m_HeroManager.IsDialogueActive ||
            m_HeroManager.Leveling != LevelingMethod.Automatic || economy == null)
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
        EnemyData enemyData = enemy.GetEnemyData();
        EnemyClass enemyClass = enemyData.EnemyClass;
        Hero killer = damage?.Target == enemy ? damage.Attacker as Hero : null;
        bool hasDirectCredit = killer != null && killer.CombatantState != null;
        if (running && encounterLifetime == EncounterLifetime.Active && CurrentGameState == GameState.Fight)
        {
            if (IsMilestoneEnemy(enemy))
            {
                tarotWave?.RecordEnemyDefeat(enemyData.enemyTags);
                tarotHost?.TarotLoadout.OnEnemyDefeated();
            }

            if (tarotWave != null && m_EnemyManager.GetEnemyList().Count == 0)
                CaptureTarotSurvivors();

            var input = new EnemyDropInput(enemyClass, enemy.currentLevel.Value,
                hasDirectCredit ? DropStats.Read(killer) : enemy.DropCredit);
            lastDefeatedEnemy = input;
            highestDefeatedLevel = Mathf.Max(highestDefeatedLevel, input.Level);
            RolledItem item = itemDrops?.Roll(input);
            if (item != null)
                combatDrops.Add(item);
            if (hasDirectCredit && IsMilestoneEnemy(enemy))
                RecordHeroMilestone(killer, HeroMilestoneMetric.Kills, 1);
        }

        DialogueCoordinatorService.RecordEnemyDefeat(enemyClass, dialogueRunId, m_HeroManager.GetHeroParty());
        if (hasDirectCredit)
            economy?.AwardEnemyDefeat(enemy, killer);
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
        if (trackedTarot.Count > 0)
        {
            tarotWave = new TarotWaveClear(encounter, 0, null)
            {
                StartedInAdventureNewGamePlus = !chaos && m_LevelManager.NewGamePlusCycle > 0
            };
            startingTarotHeroes = m_HeroManager.GetHeroParty().Where(hero => hero != null && hero.IsAlive).ToArray();
        }
        combatDrops.Clear();
        highestDefeatedLevel = 0;
        lastDefeatedEnemy = null;
        encounterLifetime = EncounterLifetime.Active;
        bool wasResting = waitingForNextWave;
        if (wasResting)
            SetPartyResting(false);
        if (activeEncounter == encounter && (CurrentGameState == GameState.Victory || CurrentGameState == GameState.Resting))
            RequestGameStateChange(GameState.Fight);
        if (activeEncounter == encounter && CurrentGameState == GameState.Fight)
        {
            EncounterLog.Spawn(m_LevelManager, m_EnemyManager.GetEnemyList());
            tarotHost?.TarotLoadout.BeginEncounter();
            if (activeEncounter != encounter || CurrentGameState != GameState.Fight)
                return;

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
        if (IsCombatActive() && m_EnemyManager.GetEnemyList().Count > 0)
        {
            if (tarotWave != null)
                tarotWave.CombatSeconds += elapsed;
            tarotHost?.TarotLoadout.AdvanceEncounter(elapsed);
        }
        module?.Tick();
        if (encounterLifetime != EncounterLifetime.Preparing || m_HeroManager.IsDialogueActive)
            return;

        if (CurrentGameState == GameState.Reward)
        {
            if (!rewardTimerCancelled)
            {
                rewardSecondsRemaining -= elapsed;
                if (rewardSecondsRemaining <= 0f)
                    ClaimWaveRewards();
            }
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
            bossUniqueTemplateId = wave.BossUniqueTemplateId;
            ActivateWave(encounter);
        }
        else if (CanCommitWave(encounter))
            SkipFailedWave(wave, encounter);
    }

    public void SkipReward() { }

    void OpenWaveRewards(WaveRewardQuality quality)
    {
        PendingReward = quality;
        RewardWindowId = Guid.NewGuid();
        rewardSecondsRemaining = RewardDuration;
        rewardTimerCancelled = false;
        RewardSaveFailed = false;
        RequestGameStateChange(GameState.Reward);
    }

    internal void CancelRewardTimer(Guid windowId)
    {
        if (windowId == RewardWindowId && ShowsWaveRewards)
            rewardTimerCancelled = true;
    }

    internal bool TryQueueUniqueReward(string occurrenceId, string templateId, int level)
    {
        RolledItem item = StageUniqueReward(occurrenceId, templateId, level);
        if (item == null)
            return false;
        if (SaveParty())
            return true;

        earnedItems.Remove(item);
        uniqueOccurrences.Remove(occurrenceId);
        return false;
    }

    void IGameMode.GrantDevItems()
    {
        if (!running || savedProgression == null || resolvingRewards || itemDrops == null)
            return;

        var rewards = itemDrops.GenerateDevItems(m_LevelManager.currentLevelInZone + 1);
        if (rewards.Length == 0)
            return;

        // Keep overflow for the next reward window without selling existing gear.
        var claimed = rewards.Take(CampaignInventory.Capacity - Inventory.Count).ToArray();
        int previousCount = earnedItems.Count;
        earnedItems.AddRange(rewards.Skip(claimed.Length));
        if (!SaveParty(claimed: claimed))
        {
            earnedItems.RemoveRange(previousCount, earnedItems.Count - previousCount);
            return;
        }
        Inventory.GrantRewards(claimed, Array.Empty<OwnedItem>());
    }

    RolledItem StageUniqueReward(string occurrenceId, string templateId, int level, HeroClass hero = HeroClass.None)
    {
        if (!running || savedProgression == null || string.IsNullOrWhiteSpace(occurrenceId) ||
            uniqueOccurrences.Contains(occurrenceId))
            return null;

        RolledItem item = itemDrops?.GenerateUnique(templateId, level, hero);
        if (item != null)
        {
            uniqueOccurrences.Add(occurrenceId);
            earnedItems.Add(item);
        }
        return item;
    }

    bool StageHeroMilestone(ItemBaseAsset template, long milestone, int level)
    {
        string id = $"hero-milestone/{template.ItemId}/{milestone.ToString(CultureInfo.InvariantCulture)}";
        return uniqueOccurrences.Contains(id) ||
            StageUniqueReward(id, template.ItemId, level, template.HeroSource) != null;
    }

    HeroMilestoneProgress GetHeroMilestoneProgress(ItemBaseAsset template)
    {
        if (!heroMilestones.TryGetValue(template.ItemId, out HeroMilestoneProgress progress))
        {
            progress = new HeroMilestoneProgress { templateId = template.ItemId };
            heroMilestones.Add(template.ItemId, progress);
        }
        return progress;
    }

    IEnumerable<ItemBaseAsset> HeroMilestoneItems(Hero hero, HeroMilestoneMetric metric)
    {
        HeroClass heroClass = hero.GetHeroData()?.HeroClass ?? HeroClass.None;
        return (itemDrops?.HeroItems ?? Array.Empty<ItemBaseAsset>()).Where(item =>
            item.HeroSource == heroClass && item.HeroMilestoneMetric == metric && item.HeroMilestoneInterval > 0);
    }

    internal void RecordHeroDamage(Actor attacker, Actor target, float amount)
    {
        if (attacker is Hero dealer && target is Enemy enemy && IsMilestoneEnemy(enemy))
            RecordHeroMilestone(dealer, HeroMilestoneMetric.DamageDealt, amount);
        else if (attacker is Enemy source && IsMilestoneEnemy(source) && target is Hero recipient)
            RecordHeroMilestone(recipient, HeroMilestoneMetric.DamageTaken, amount);
    }

    static bool IsMilestoneEnemy(Enemy enemy) => enemy.GetEnemyData()?.EnemyClass != EnemyClass.TrainingDummy;

    internal void RecordHeroMilestone(Hero hero, HeroMilestoneMetric metric, float amount)
    {
        if (!IsCombatActive() || savedProgression == null || !(amount > 0) || float.IsInfinity(amount))
            return;

        bool earned = false;
        foreach (ItemBaseAsset template in HeroMilestoneItems(hero, metric))
        {
            HeroMilestoneProgress progress = GetHeroMilestoneProgress(template);
            progress.total += amount;
            // A single action crossing several thresholds earns one copy at the current hero level.
            const double MaxMilestoneIndex = 9_007_199_254_740_991d;
            long reached = (long)Math.Min(MaxMilestoneIndex, progress.total / template.HeroMilestoneInterval);
            if (reached > progress.awarded && StageHeroMilestone(template, reached, hero.currentLevel.Value))
            {
                progress.awarded = reached;
                earned = true;
            }
        }

        if (earned)
            SaveParty();
    }

    internal void ClaimWaveRewards(bool quitting = false)
    {
        ResolveWaveRewards(sell: false, quitting: quitting);
    }

    internal void OpenInventoryDuringRewards() => CancelRewardTimer(RewardWindowId);

    internal void SellWaveRewards(string itemId = null)
    {
        ResolveWaveRewards(sell: true, itemId: itemId);
    }

    void ResolveWaveRewards(bool sell, string itemId = null, bool quitting = false)
    {
        if (!running || resolvingRewards || CurrentGameState != GameState.Reward ||
            (!quitting && !ShowsWaveRewards))
            return;

        RolledItem[] selected = waveItems.Where(item => itemId == null || item.instanceId == itemId).ToArray();
        if (selected.Length == 0)
            return;

        resolvingRewards = true;
        try
        {
            BigInteger saleTotal = BigInteger.Zero;
            OwnedItem[] autoSales = null;
            if (sell)
                foreach (RolledItem item in selected)
                    saleTotal += item.essenceSaleValue;
            else
            {
                selected = Inventory.PlanRewardClaim(selected, out autoSales);
                rewardTimerCancelled = true;
                if (selected.Length == 0)
                {
                    if (quitting)
                        SaveParty();
                    return;
                }
                foreach (OwnedItem item in autoSales)
                    saleTotal += item.item.essenceSaleValue;
            }

            RolledItem[] remaining = waveItems.Except(selected).ToArray();
            RewardSaveFailed = !SaveParty(remaining, sell ? null : selected, saleTotal, autoSales);
            if (RewardSaveFailed)
            {
                rewardTimerCancelled = true;
                return;
            }

            // The checkpoint already has the completed change when observers are notified.
            waveItems.Clear();
            waveItems.AddRange(remaining);
            if (sell)
                economy.CreditEssence(saleTotal);
            else
                Inventory.GrantRewards(selected, autoSales);
            if (running && waveItems.Count == 0 && !quitting)
                BeginRest();
        }
        finally
        {
            resolvingRewards = false;
        }
    }

    WaveRewardSave CaptureWaveRewards(RolledItem[] pendingOverride = null) => new WaveRewardSave
    {
        pending = pendingOverride ?? waveItems.ToArray(),
        earned = earnedItems.ToArray(),
        uniqueOccurrences = uniqueOccurrences.ToArray(),
        heroMilestones = heroMilestones.Values.ToArray(),
        consecutiveDryWaves = consecutiveDryWaves,
        restLevelKey = m_LevelManager.GetLevelSaveKey(restDialogueLevel),
        restContext = restContext,
        restDelay = waveSecondsRemaining,
        quality = PendingReward
    };

    void RestoreWaveRewards(WaveRewardSave save)
    {
        waveItems.Clear();
        earnedItems.Clear();
        uniqueOccurrences.Clear();
        heroMilestones.Clear();
        consecutiveDryWaves = Mathf.Clamp(save?.consecutiveDryWaves ?? 0, 0, DryWavesBeforeGuaranteedDrop);
        if (save == null)
            return;

        var seen = new HashSet<string>(StringComparer.Ordinal);
        void RestoreItems(RolledItem[] source, List<RolledItem> target)
        {
            if (source == null) return;
            foreach (RolledItem item in source)
                if (Inventory.CanAdd(item) && seen.Add(item.instanceId))
                    target.Add(item);
        }

        RestoreItems(save.pending, waveItems);
        RestoreItems(save.earned, earnedItems);
        if (save.uniqueOccurrences != null)
            uniqueOccurrences.UnionWith(save.uniqueOccurrences);
        foreach (HeroMilestoneProgress progress in save.heroMilestones ?? Array.Empty<HeroMilestoneProgress>())
            if (progress != null && !string.IsNullOrEmpty(progress.templateId) &&
                progress.total >= 0 && !double.IsInfinity(progress.total) && progress.awarded >= 0)
                heroMilestones[progress.templateId] = progress;
        if (waveItems.Count > 0)
        {
            restDialogueLevel = m_LevelManager.FindSavedLevel(save.restLevelKey);
            restContext = save.restContext;
            waveSecondsRemaining = save.restDelay;
            PendingReward = save.quality;
        }
    }

    private void BeginRest()
    {
        RewardWindowId = Guid.Empty;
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
        tarotWave = null;
        startingTarotHeroes = Array.Empty<Hero>();
        tarotHost?.TarotLoadout.EndEncounter();
        encounterLifetime = EncounterLifetime.Cancelled;
        waveSecondsRemaining = 0f;
        rewardSecondsRemaining = 0f;
        RewardWindowId = Guid.Empty;
        combatDrops.Clear();
        lastDefeatedEnemy = null;
        waveItems.Clear();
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
            lastSavedParty = save.heroes;
            RestoreWaveRewards(save.waveRewards);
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

        if (trackedTarot.Count > 0)
        {
            HeroClass heroClass = hero.GetHeroData()?.HeroClass ?? HeroClass.None;
            if (heroClass != HeroClass.None)
                pendingTarotRecruitments.Add(heroClass);
            pendingTarotHeroLevel = Math.Max(pendingTarotHeroLevel, hero.currentLevel.Value);
        }

        if (!StartsNewPartyOnRecruit)
        {
            Inventory.RosterChanged();
            SaveParty();
            return;
        }

        Inventory.Restore(null);
        RestoreWaveRewards(null);
        lastSavedParty = null;
        economy.RestoreEssence(0, 0);
        if (!CanStartRun)
            return;
        savedProgression = m_LevelManager.CaptureCampaignCheckpoint();
        SaveParty();
        BeginRun();
    }

    public void HeroLevelCommitted() => SaveParty();

    internal void HeroLevelCommitted(Hero hero, int previousLevel)
    {
        int level = hero.currentLevel.Value;
        if (trackedTarot.Count > 0)
            pendingTarotHeroLevel = Math.Max(pendingTarotHeroLevel, level);
        foreach (ItemBaseAsset template in HeroMilestoneItems(hero, HeroMilestoneMetric.Level))
        {
            int interval = template.HeroMilestoneInterval;
            int reached = level / interval;
            if (reached <= previousLevel / interval)
                continue;

            HeroMilestoneProgress progress = GetHeroMilestoneProgress(template);
            if (reached > progress.awarded && StageHeroMilestone(template, reached, level))
                progress.awarded = reached;
        }
        HeroLevelCommitted();
    }

    internal void HeroDepartureCommitted() => SaveParty();

    void BeginRun()
    {
        if (!EncounterLog.Active)
            EncounterLog.Begin();
        m_EnemyManager.ResetEnemies();
        if (!CanStartRun)
            return;

        bool hasRewards = waveItems.Count > 0;
        float delay = hasRewards ? waveSecondsRemaining : progressionDelays.openingWave;
        Guid encounter = ScheduleWave(m_LevelManager.GetCurrentWave(), delay);
        if (hasRewards)
            OpenWaveRewards(PendingReward);
        else
            RequestGameStateChange(GameState.Fight);
        if ((CurrentGameState == GameState.Fight || CurrentGameState == GameState.Reward) &&
            (pendingEncounter == encounter || activeEncounter == encounter))
            RuntimeEvents.GameStarted.PublishSafely(Unit.Value, Debug.LogException);
    }

    internal bool SaveBeforeSwitch()
    {
        if (!running || CurrentGameState == GameState.Menu)
            return true;

        savedProgression = m_LevelManager.CaptureCampaignCheckpoint();
        return SaveParty();
    }

    bool SaveParty(RolledItem[] pendingOverride = null, RolledItem[] claimed = null,
        BigInteger sale = default, OwnedItem[] autoSales = null, InventorySave inventoryOverride = null)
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
        // A wiped party retries from its last saved roster. Inventory and earned rewards can still change.
        if (party.Length == 0)
            party = lastSavedParty;
        if (party == null || party.Length == 0)
            return false;

        var tarotChanges = new List<(TarotDefinition Card, int PreviousRank, int Rank)>();
        bool settleTarot = trackedTarot.Count > 0 && HasPendingTarotProgress;
        bool saved = checkpoint.Save(new CampaignRunSave
        {
            version = CampaignRunSave.CurrentVersion,
            dialogueRunId = dialogueRunId,
            progression = savedProgression,
            heroes = party,
            inventory = inventoryOverride ?? Inventory.Capture(claimed, autoSales),
            waveRewards = CaptureWaveRewards(pendingOverride),
            essence = (economy.Essence.Value + sale).ToString(CultureInfo.InvariantCulture),
            essenceEarned = (economy.EssenceEarned + sale).ToString(CultureInfo.InvariantCulture)
        }, settleTarot ? (profile, campaign) =>
            TarotCollectionStore.SettleWaveClears(profile, campaign, trackedTarot, pendingTarotClears, tarotChanges,
                pendingTarotRecruitments, pendingTarotHeroLevel)
            : null);
        if (saved)
        {
            lastSavedParty = party;
            if (settleTarot)
            {
                pendingTarotClears.Clear();
                pendingTarotRecruitments.Clear();
                pendingTarotHeroLevel = 0;
                foreach (var change in tarotChanges)
                {
                    string cardName = tarotHost.GetRankedTarotName(change.Card.Id);
                    if (change.PreviousRank == 0 && change.Rank > 0)
                        EncounterLog.Add(EncounterEvent.Progress, $"Tarot unlocked: {cardName}.");
                    else if (change.Rank > change.PreviousRank)
                        EncounterLog.Add(EncounterEvent.Progress, $"{cardName} reached rank {change.Rank}.");
                    tarotHost.EquippedTarot.RefreshProgress(change.Card, change.PreviousRank, change.Rank);
                }
            }
        }
        return saved;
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

        IReadOnlyList<Hero> party = m_HeroManager.GetHeroParty();
        if (party.Count > 0 && !party.Any(hero => hero != null && hero.IsAlive))
        {
            PartyWiped();
            return;
        }

        waitingForNextWave = true;
        RequestGameStateChange(GameState.Victory);
        if (activeEncounter != encounter || CurrentGameState != GameState.Victory)
            return;

        activeEncounter = Guid.Empty;
        encounterLifetime = EncounterLifetime.Completed;
        tarotHost?.TarotLoadout.EndEncounter();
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
        if (tarotWave != null && tarotWave.EnemyKills > 0)
        {
            bool completedZoneBoundary = result.Step is ProgressionStep.ZoneCompleted or ProgressionStep.CycleCompleted;
            tarotWave.ClearedFirstAdventureZone = !chaos && completedZoneBoundary && result.CompletedEncounter.Zone == 0;
            tarotWave.EnteredAdventureNewGamePlus = !chaos && !tarotWave.StartedInAdventureNewGamePlus &&
                result.Step == ProgressionStep.CycleCompleted;
            pendingTarotClears.Add(tarotWave);
        }
        tarotWave = null;
        startingTarotHeroes = Array.Empty<Hero>();
        if (completedZone != null && (result.Step is ProgressionStep.ZoneCompleted or ProgressionStep.CycleCompleted))
            DialogueCoordinatorService.RecordZoneCompletion(completedZone, dialogueRunId,
                m_HeroManager.GetHeroParty());
        if (bossDefeated)
        {
            RolledItem unique = itemDrops?.GenerateUnique(bossUniqueTemplateId, highestDefeatedLevel);
            if (unique != null)
                combatDrops.Add(unique);
        }
        ApplyGuaranteedDrop();
        waveItems.AddRange(combatDrops);
        waveItems.AddRange(earnedItems);
        combatDrops.Clear();
        earnedItems.Clear();
        ScheduleFollowingWave(result, completedLevel, true, reward);
    }

    private void ApplyGuaranteedDrop()
    {
        if (combatDrops.Count > 0)
        {
            consecutiveDryWaves = 0;
            return;
        }
        if (lastDefeatedEnemy is not EnemyDropInput lastKill || itemDrops == null)
            return;

        consecutiveDryWaves = Mathf.Min(consecutiveDryWaves + 1, DryWavesBeforeGuaranteedDrop);
        if (consecutiveDryWaves < DryWavesBeforeGuaranteedDrop)
            return;

        RolledItem item = itemDrops.GenerateGuaranteed(lastKill);
        if (item != null)
        {
            combatDrops.Add(item);
            consecutiveDryWaves = 0;
        }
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
        if (savedProgression != null)
        {
            savedProgression = m_LevelManager.CaptureCampaignCheckpoint();
            SaveParty();
        }
        if (waveItems.Count == 0)
            BeginRest();
        else
            OpenWaveRewards(reward);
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
                return newState == GameState.Fight || (newState == GameState.Reward && waveItems.Count > 0);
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
