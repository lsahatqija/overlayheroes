using UnityEngine;
using Sisus.Init;
using System;
using OverlayHeroes.Core;
using System.Collections.Generic;
using OverlayHeroes.Loadouts;

namespace OverlayHeroes.Runtime
{

internal enum GameModeSelection { Adventure, Chaos }

public class GameManager : MonoBehaviour<LevelManager, EconomyManager>, IGameModeHost
{
    const string GameModePreference = "overlayheroes.gameMode";
    LevelManager m_LevelManager;
    HeroManager m_HeroManager;
    EnemyManager m_EnemyManager;
    EconomyManager m_EconomyManager;
    [SerializeField] public int maxHeroesInParty = 4;
    [SerializeField] public int maxEnemiesInParty = 4;
    [SerializeField] ProgressionPresentationDelays progressionDelays = new ProgressionPresentationDelays();

    public int currentLevel = 1;

    public GameState CurrentGameState { get; private set; } = GameState.Intro;
    IGameMode activeMode;
    Func<IGameMode> modeFactory;
    bool startupReady;
    bool requireActorPresentation;
    bool switchingMode;
    bool modeDisabled;
    bool tickingMode;
    bool startAfterTick;
    bool publishMenuAfterTick;

    internal bool StartupReady => startupReady;
    internal bool ChaosAvailable => startupReady && m_LevelManager?.SupportsChaos == true;
    internal GameModeSelection SelectedMode { get; private set; }
    internal HeroManager Heroes => m_HeroManager;
    internal LevelManager Levels => m_LevelManager;
    internal IGameMode ActiveMode => activeMode;
    internal TarotCollectionStore TarotCollection { get; } = new TarotCollectionStore();
    internal const string FoolId = "TSO-00-TheFool";
    internal OverlayHeroes.Loadouts.TarotDefinition Fool { get; private set; }
    internal const string DeathId = "TSO-13-Death";
    internal OverlayHeroes.Loadouts.TarotDefinition Death { get; private set; }
    readonly Dictionary<string, string> rankedTarotNames = new Dictionary<string, string>(StringComparer.Ordinal);
    internal IReadOnlyList<TarotDefinition> RankedTarot { get; private set; } = Array.Empty<TarotDefinition>();
    internal string GetRankedTarotName(string id) => rankedTarotNames.TryGetValue(id, out string name) ? name : id;
    internal SavedTarotLoadout EquippedTarot { get; } = new SavedTarotLoadout(new PlayerSaveFile());
    internal OverlayHeroes.Loadouts.PartyTarotLoadout TarotLoadout => EquippedTarot.Effects;
    public CampaignInventory Inventory => (activeMode as CampaignGameMode)?.Inventory;
    public WaveRewardQuality PendingReward => activeMode?.PendingReward ?? WaveRewardQuality.None;
    internal bool IsEncounterResting => CurrentGameState is GameState.Victory or GameState.Reward or GameState.Resting ||
        activeMode?.IsEncounterResting == true;
    internal bool CanCommitWave(Guid encounter) => activeMode?.CanCommitWave(encounter) == true;
    internal void WaveCompleted(Guid encounter) => activeMode?.WaveCompleted(encounter);
    internal void AwardEnemyDefeat(Enemy enemy, DamageInfo damage) => activeMode?.AwardEnemyDefeat(enemy, damage);
    internal int? GetRecruitmentCost(GameObject prefab, out IGameMode issuingMode)
    {
        issuingMode = EnsureMode();
        return issuingMode?.GetRecruitmentCost(prefab);
    }
    internal void AutoLevelHeroes() => activeMode?.AutoLevelHeroes();
    internal void HeroLevelCommitted(Hero hero, int previousLevel)
    {
        if (activeMode is CampaignGameMode campaign)
            campaign.HeroLevelCommitted(hero, previousLevel);
        else
            activeMode?.HeroLevelCommitted();
    }

    internal void RecordHeroDamage(Actor attacker, Actor target, float amount) =>
        Campaign?.RecordHeroDamage(attacker, target, amount);

    internal void RecordHeroHealing(Hero hero, float amount) =>
        Campaign?.RecordHeroMilestone(hero, HeroMilestoneMetric.HealingDealt, amount);
    internal void RecruitmentCommitted(IGameMode recruitingMode, Hero hero)
    {
        if (ReferenceEquals(recruitingMode, activeMode))
            recruitingMode.RecruitmentCommitted(hero);
    }

    public void StartGame(Hero hero) => EnsureMode()?.StartGame(hero);
    internal bool CanLoadGame => CurrentGameState == GameState.Menu && activeMode?.CanLoadGame == true;
    internal bool TryLoadGame() => CurrentGameState == GameState.Menu && activeMode?.TryLoadGame() == true;
    public void GameOver(Unit _) => activeMode?.PartyWiped();
    public void SkipReward() => activeMode?.SkipReward();
    public void ResetGame()
    {
        if (CurrentGameState != GameState.Intro && activeMode?.CanReset() == true)
            SwitchMode(modeFactory, restarting: true);
    }

    IGameMode CreateCampaign() => new CampaignGameMode(m_LevelManager, m_HeroManager, m_EnemyManager,
        m_EconomyManager, progressionDelays, moduleAsset: RuntimeAssets.Catalog?.campaignModule,
        itemDrops: CombatItemDrops.Create(RuntimeAssets.Catalog));

    IGameMode CreateChaos() => new CampaignGameMode(m_LevelManager, m_HeroManager, m_EnemyManager,
        m_EconomyManager, progressionDelays, new CampaignCheckpoint(chaos: true),
        RuntimeAssets.Catalog?.campaignModule, chaos: true, itemDrops: CombatItemDrops.Create(RuntimeAssets.Catalog));

    internal bool TrySelectMode(GameModeSelection selection)
    {
        if (!ChaosAvailable || switchingMode || modeDisabled || selection == SelectedMode)
            return false;
        if (activeMode is CampaignGameMode campaign && !campaign.SaveBeforeSwitch())
            return false;

        GameModeSelection previousSelection = SelectedMode;
        SelectedMode = selection;
        if (!SwitchMode(selection == GameModeSelection.Chaos ? CreateChaos : CreateCampaign,
                restarting: false, resetRun: true))
        {
            SelectedMode = previousSelection;
            return false;
        }
        try
        {
            PlayerPrefs.SetInt(GameModePreference, (int)selection);
            PlayerPrefs.Save();
        }
        catch (PlayerPrefsException exception)
        {
            Debug.LogWarning($"Game mode selection could not be saved. {exception.Message}");
        }
        return true;
    }

    IGameMode EnsureMode()
    {
        if (startupReady && activeMode == null && !switchingMode && !modeDisabled)
        {
            modeFactory ??= CreateCampaign;
            activeMode = modeFactory();
            activeMode.Start(this);
        }
        return activeMode;
    }

    internal bool ReplaceMode(Func<IGameMode> factory)
    {
        if (factory == null)
            throw new ArgumentNullException(nameof(factory));
        if (CurrentGameState != GameState.Menu)
            return false;
        return SwitchMode(factory, restarting: false);
    }

    bool SwitchMode(Func<IGameMode> factory, bool restarting, bool resetRun = false)
    {
        if (switchingMode || modeDisabled)
            return false;

        switchingMode = true;
        try
        {
            StopMode(restarting);
            if (modeDisabled)
                return false;
            if (resetRun)
            {
                m_HeroManager.ClearParty();
                m_EconomyManager.InitializeEconomyManager();
            }
            modeFactory = factory;
            if (tickingMode)
            {
                // Tick may still be rolling back staged actors after the mode loses authority.
                startAfterTick = true;
                publishMenuAfterTick = restarting || resetRun;
                return true;
            }
            StartSelectedMode();
        }
        finally
        {
            if (!startAfterTick)
                switchingMode = false;
        }

        if (activeMode == null || modeDisabled)
            return false;
        if (restarting || resetRun || CurrentGameState != GameState.Menu)
            PublishGameState(GameState.Menu);
        return true;
    }

    void StartSelectedMode()
    {
        activeMode = modeFactory();
        activeMode.Start(this);
    }

    void StopMode(bool restarting)
    {
        IGameMode previous = activeMode;
        activeMode = null;
        previous?.Stop(restarting);
    }

    void OnEnable()
    {
        modeDisabled = false;
        if (CurrentGameState == GameState.Menu)
            EnsureMode();
    }

    void OnDisable()
    {
        modeDisabled = true;
        StopMode(restarting: false);
        if (CurrentGameState != GameState.Intro)
            CurrentGameState = GameState.Menu;
    }

    void OnDestroy() => OnDisable();

    void OnApplicationQuit() => (activeMode as CampaignGameMode)?.ClaimWaveRewards(quitting: true);

    internal CampaignGameMode Campaign => activeMode as CampaignGameMode;

    public bool TryQueueUniqueReward(string occurrenceId, string templateId, int level) =>
        Campaign?.TryQueueUniqueReward(occurrenceId, templateId, level) == true;

    private void LateUpdate()
    {
        if (Constants.Dev_Item_Proc && Input.GetKeyDown(KeyCode.F12) &&
            (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
            activeMode?.GrantDevItems();

        AdvanceWaveCountdown(CurrentGameState == GameState.Reward ? Time.unscaledDeltaTime : Time.deltaTime);
        currentLevel = (m_LevelManager?.currentLevelInZone ?? 0) + 1;
    }
    internal void AdvanceWaveCountdown(float elapsed)
    {
        if (activeMode == null || switchingMode || tickingMode)
            return;

        tickingMode = true;
        try
        {
            activeMode.Tick(elapsed);
        }
        finally
        {
            tickingMode = false;
            if (startAfterTick)
            {
                startAfterTick = false;
                try
                {
                    if (!modeDisabled)
                        StartSelectedMode();
                }
                finally
                {
                    switchingMode = false;
                }

                if (activeMode != null && (publishMenuAfterTick || CurrentGameState != GameState.Menu))
                    PublishGameState(GameState.Menu);
            }
        }
    }

    void IGameModeHost.RequestGameStateChange(IGameMode source, GameState state)
    {
        if (!switchingMode && ReferenceEquals(source, activeMode))
            RequestGameStateChange(state);
    }

    void IGameModeHost.RequestRestart(IGameMode source)
    {
        if (!switchingMode && ReferenceEquals(source, activeMode))
            ResetGame();
    }

    internal EconomyManager Economy => m_EconomyManager;

    internal bool PlayHeroQuip(DialogueTrigger trigger, Hero hero) =>
        activeMode?.PlayHeroQuip(trigger, hero) == true;

    protected override void Init(LevelManager levelManager, EconomyManager economyManager)
    {
        m_LevelManager = levelManager;
        m_EconomyManager = economyManager;
    }

    internal void InitializeGameplayServices(HeroManager heroes, EnemyManager enemies)
    {
        requireActorPresentation = true;
        m_HeroManager = heroes;
        m_EnemyManager = enemies;
        heroes.InitializeHeroManager(maxHeroesInParty, this);
        enemies.InitializeEnemyManager(maxEnemiesInParty, this);
        m_EconomyManager.InitializeEconomyManager();
    }

    internal void OpenStartupGate() => startupReady = true;

    internal void ActivateInitialMode()
    {
        TarotCard[] tarotCards = Resources.LoadAll<TarotCard>("TarotCards");
        var ranked = new List<TarotDefinition>();
        rankedTarotNames.Clear();
        foreach (TarotCard card in tarotCards)
        {
            if (card.ranks == null || card.ranks.Count == 0)
                continue;

            TarotDefinition definition = card.CreateDefinition();
            rankedTarotNames.Add(definition.Id, card.cardName);
            ranked.Add(definition);
        }
        var catalog = new TarotCatalog(ranked);
        RankedTarot = catalog.Definitions;
        Fool = catalog.Find(FoolId);
        Death = catalog.Find(DeathId);
        EquippedTarot.Restore(tarotCards);
        if (m_LevelManager.SupportsChaos &&
            PlayerPrefs.GetInt(GameModePreference) == (int)GameModeSelection.Chaos)
            SelectedMode = GameModeSelection.Chaos;
        modeFactory = SelectedMode == GameModeSelection.Chaos ? CreateChaos : CreateCampaign;
        var mode = modeFactory();
        mode.Start(this);
        activeMode = mode;
        OpenStartupGate();
        PublishGameState(GameState.Menu);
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
        if (requireActorPresentation &&
            (!prefab.TryGetComponent(out ActorPresentation presentation) || !presentation.HasBindings))
        {
            Debug.LogWarning($"Cannot spawn {prefab.name}: sprite and animator bindings are required.", prefab);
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

    public bool TryLevelUp(Hero hero) => m_EconomyManager.TryLevelUp(hero);

    public void RequestGameStateChange (GameState newState)
    {
        if (!startupReady || switchingMode || modeDisabled)
            return;

        if (!IsValidTransition(CurrentGameState, newState))
        {
            Logging.Instance.Log($"Invalid state transition from {CurrentGameState} to {newState}", LoggingLevel.Warning);
            return;
        }

        EnsureMode();
        PublishGameState(newState);
    }

    private void PublishGameState(GameState newState)
    {
        CurrentGameState = newState;
        RuntimeEvents.GameStateChanged.PublishSafely(newState, Debug.LogException);
        Logging.Instance.Log($"Game state changed to {newState}");
    }

    public bool IsValidTransition(GameState currentState, GameState newState) =>
        currentState == GameState.Intro
            ? newState == GameState.Menu
            : EnsureMode()?.IsValidTransition(currentState, newState) == true;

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
