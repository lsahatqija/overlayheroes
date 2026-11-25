# Overlay Heroes: current architecture

Source snapshot: 25 November 2026. This describes the checked-in implementation, without architectural critique. Arrows represent calls/data access unless marked as signals. Static inspection establishes code paths, not successful execution in a running player.

Standalone UML diagrams are available as editable PlantUML sources in this folder:

* [System overview (component diagram)](system-overview.puml)
* [Actor relationships (class diagram)](actor-relationships.puml)
* [Ability activation (sequence diagram)](ability-activation.puml)
* [Encounter progression (sequence diagram)](encounter-progression.puml)

Open these `.puml` files in a PlantUML-compatible viewer to render or export SVG/PNG. The Mermaid versions below remain available for Markdown viewers.

## System overview

```mermaid
flowchart TB
    DI["Sisus Init: service injection"] --> GM[GameManager]
    DI --> HM[HeroManager]
    DI --> EM[EnemyManager]
    DI --> LM[LevelManager]
    DI --> EC[EconomyManager]
    GM -->|initialize / request wave| LM
    GM -->|initialize / spawn / reset| EM
    GM -->|initialize| HM
    GM -->|initialize / level-up transaction| EC
    LM --> CP[CampaignProgression]
    HM -->|instantiate / order / retire| H[Hero : Actor]
    EM -->|instantiate / order / retire| E[Enemy : Actor]
    H --> A[Per-actor Ability clones]
    E --> A
    A -->|query parties| HM
    A -->|query parties| EM
    A --> CE[CombatEvents command helpers]
    CE -->|damage / heal| ACT[Target Actor]
    CE --> SH[StatusEffectHandler / HeroBuffHandler]
    ACT --> CR[CombatResolver + CombatantState]
    SH -->|modifiers / ticks| ACT
    H -. recruitment / wipe .-> RE[RuntimeEvents]
    HM -. recruitment / wipe .-> RE
    EM -. spawned / wipe .-> RE
    RE -.-> GM
    ACT -. results .-> CS[CombatEvents signals]
    E -. EnemyDefeated .-> CS
    CS -.-> EC
    CS -.-> HM
    CS -.-> DN[DamageNumbersService]
    RE -.-> UI[Menus / dialogue / presentation]
    CAT[RuntimeContentCatalog + authored assets] --> LM
    CAT --> UI
    CAT --> GS[GameSettings]
    GS -. CharacterSizeChanged .-> RE
```

The runtime assembly (`Assets/Scripts/OverlayHeroes.Runtime.asmdef`) references the engine-independent Core assembly and Sisus Init. Core has no Unity engine references and contains combat, modifiers, progression, loadouts, dialogue, signals, retirement and suspension policies. Unity components adapt these models to GameObjects, ScriptableObjects, animations, coroutines and UI. The Windows overlay has its own assembly. Editor tooling and EditMode/PlayMode tests live separately.

## Managers and dependency wiring

Services are declared with `[Service]`; generic `MonoBehaviour<T...>` bases receive dependencies through `Init`. These are ordinary stored references after injection, rather than messages broadcast through a manager bus. `Logging.Instance` is an explicit singleton. `RuntimeAssets.Catalog` is a static, lazily loaded Resources reference.

| Component | Injected dependencies | Responsibility and communication |
|---|---|---|
| GameManager | LevelManager, EnemyManager, HeroManager, EconomyManager | Initializes managers; owns game-state transitions; receives recruit/wipe signals; requests waves and handles encounter completion; delegates level-up purchases. |
| LevelManager | GameSettings (currently unused in Init) | Reads zones from the catalog; wraps CampaignProgression; selects normal/boss waves and exposes progress/checkpoints. |
| HeroManager | GameSettings, HeroSpawnPositionService | Owns live party list; instantiates recruits; orders by preference; moves heroes to slots; retires dead heroes; publishes recruit/wipe; listens for kills and size changes. |
| EnemyManager | GameSettings, EnemySpawnPositionService | Owns live enemy list; waits five seconds before a requested wave; instantiates and orders enemies; retires deaths; publishes spawned/wipe; resets enemies. |
| EconomyManager | GameSettings | Owns observable Gold/Essence; awards Essence from EnemyDefeated when attacker is Hero; spends Essence and applies hero level-up. |
| GameSettings | None | Clones catalog defaults; exposes setting commands; persists through settings asset methods; publishes size/dialogue changes. |
| DamageNumbersService | GameManager, GameSettings | Subscribes to damage, healing and status activation; instantiates and animates presentation text using catalog assets. |
| DialogueCoordinatorService | HeroManager | Receives boss signals; queues boss lines and an eligible hero response; exposes Core dialogue queue. |
| Spawn position services | None | Hero/enemy subclasses of SpawnPositionManager; expose serialized Transform slot lists. |
| Logging | None | Singleton logging facade with editor-only output. |

`GameManager.Start` initializes level, hero, enemy and economy managers in that order, enters Menu, then subscribes to recruitment. `EntryPoint` contains empty Start/Update methods: its comment about loading the whole scene from prefabs is not implemented.

## Actor ownership and communication

```mermaid
classDiagram
    Actor <|-- Hero
    Actor <|-- Enemy
    Actor --> GameManager
    Actor --> HeroManager
    Actor --> EnemyManager
    Actor --> LevelManager
    Actor "1" *-- "many" Ability : runtime clones
    Actor --> CombatantState
    Actor --> CombatResolver
    Hero --> HeroData
    Enemy --> EnemyData
    StatusEffectHandler --> Actor
    Ability --> Actor : owner and selected targets
```

Actor receives all four managers. Hero/Enemy initialization loads attributes, stats and ability templates from their data assets, clones each ability and initializes it with owner and party managers. Each actor therefore has independent ability usability/cooldown state despite sharing authored templates.

Actor.Update skips dead or busy actors, attempts an ability when not recovering, then regenerates health/stamina through CombatResolver and synchronizes observable values. Busy actors also skip that regeneration path. Ability selection walks the list in order and casts the first usable entry. The busy interval and ability cooldown depend on effective attack speed. Stamina depletion starts recovery; recovery ends when stamina fills. There is no GameState check in this base update loop.

Actors generally communicate through abilities: the ability queries a manager's party, chooses target Actor references and submits damage/healing/status commands. Actors do not subscribe globally to every attack. `CombatEvents.ApplyDamage` directly calls the specified target's TakeDamage; ApplyHealing directly calls Heal before publishing a healing signal. Status/buff helpers find a component on the target. Status ticks also call the target Actor directly.

Hero calls HeroManager on death and GameManager on level-up requests. Enemy reads completed-level count from LevelManager to scale stats/rewards, publishes EnemyDefeated on death, and calls EnemyManager to retire itself. Retirement removes gameplay membership immediately and schedules GameObject destruction after five seconds through PresentationExpiry. Dismissal removes and destroys a hero directly. Hero death quips and enemy/hero animations remain presentation concerns on those objects.

HeroManager exposes a shared ability-token API, but Actor.CastAbility does not use it; it is not the scheduling mechanism for the base combat loop.

## Ability activation and effects

```mermaid
sequenceDiagram
    participant O as Owner Actor
    participant A as Ability clone
    participant P as Party managers
    participant T as Target Actor
    participant R as CombatResolver
    participant S as Combat signals
    O->>A: CanUse()
    A->>P: Query eligible actors
    O->>O: Start busy and ability cooldowns
    O->>A: Use(current stats)
    A->>O: TriggerAbilityAnimation()
    O->>O: Spend stamina / update sprite
    Note over O,A: Coroutine waits 15% of sampled animation length
    O->>A: ApplyEffect()
    A->>P: Resolve targets
    A->>T: CombatEvents.ApplyDamage(request)
    T->>R: Damage(request)
    R-->>T: DamageResult
    T->>T: Death handling if killed / synchronize state
    T->>S: DamageResolved
    S-->>S: Presentation subscribers run
```

Two ability paths coexist in `Abilities/Abillity.cs` (the filename is misspelled; the class is Ability):

* Composed Ability assets use AuthoredAbilityExecutor. Definitions cover side, position masks, alive/targetable restrictions, owner/target health restrictions, stamina conditions/cost, target count and preferences, damage, healing, stamina effects, status and VFX. Targets are selected both for eligibility and again at effect execution. Preferred status/health/stamina ordering is applied before the maximum-target limit.
* Concrete subclasses implement CheckCondition and ApplyEffect themselves. For example Knight MeleeStrike checks the enemy list and attacks index zero. Other hero/enemy subclasses live under `Abilities/Hero` and `Abilities/Enemy`; their targeting/effects are class-specific. Their scaling uses Ability's cached stats and owner attributes.

Actor controls cooldown coroutines and costs. Ability.Use computes scaling and requests animation; Actor's animation method currently forces the `Attack` name. Effect execution is delayed by a coroutine rather than an animation event. The composed executor can apply several enabled effects to each target and then create VFX. These paths call CombatEvents helpers, not a central turn queue.

CombatantState is the numerical runtime state. CombatantStateFactory maps ActorStats into Core state. CombatResolver handles damage, dodge/critical outcomes, resistance, healing, stamina and regeneration using injected random/clock adapters backed by Unity. Actor synchronizes health, stamina, alive and targetable flags back to presentation fields. Modifier handles affect effective Core stats; disposing a handle removes its contribution.

StatusEffectHandler owns buildup meters and active status coroutines per actor. Resistance and existing stacks affect buildup/thresholds. Activation publishes StatusActivated, installs disposable stat modifiers, and runs immediate/periodic effects. Poison changes attack/stamina regeneration and ticks damage/stamina; freeze changes attack speed/dodge/physical resistance and hits immediately; curse changes arcane/holy resistance and healing efficiency with damage ticks; bleed deals percentage health damage and reduces healing/regeneration. Expiry disposes modifiers and publishes StatusExpired. MetersChanged updates status presentation. HeroBuffHandler currently logs receipt; it does not implement stat changes.

## Encounter and progression flow

```mermaid
sequenceDiagram
    participant UI as Recruitment UI
    participant H as HeroManager
    participant G as GameManager
    participant L as LevelManager / CampaignProgression
    participant E as EnemyManager
    participant C as Combat
    participant W as EconomyManager
    UI->>H: AddHeroToParty(prefab)
    H-->>G: HeroRecruited
    G->>E: ResetEnemies()
    G->>L: InitializeLevel()
    L-->>G: First wave
    G->>E: InitializeWave(wave)
    G->>G: Enter Fight / publish GameStarted
    E->>E: Wait 5 seconds / SpawnWave
    E-->>UI: EnemyPartySpawned
    C-->>W: EnemyDefeated(DamageInfo)
    W->>W: Award Essence for Hero attacker
    C->>E: RemoveEnemyFromParty
    E-->>G: EnemyPartyWiped if empty
    G->>L: CompleteEncounter()
    L-->>G: ProgressionResult
    G->>G: Publish wave/boss/level/zone signals
    G->>G: Schedule ProgressLevel
    G->>L: GetCurrentWave()
    G->>E: InitializeWave(next wave)
```

The progression model decides ordinary wave, boss wave, level completion, zone completion or cycle completion. GameManager owns presentation delays (two seconds between waves/before boss, five seconds between levels/zones by default); EnemyManager adds its own five-second spawn delay. Cycle completion advances into another campaign cycle. HeroPartyWiped enters Defeat, publishes GameOver, resets progression to the zone checkpoint, returns to Menu and waits for recruitment again.

Game-state transitions are Intro→Menu→Fight; Fight→Defeat or Victory; Defeat→Menu or Resting; Victory→Menu, Fight or Resting; Resting→Menu or Fight. State changes publish GameStateChanged. These are coordinator states; they do not themselves suspend every actor.

## Event and observation model

`Core/Signal.cs` implements synchronous, in-process typed publication using delegates. Subscribe returns IDisposable; disposal unsubscribes. There is no queued delivery or network transport. Subscribers execute during Publish, so nested lifecycle transitions can occur inside the originating combat call.

| Signal family | Producers and consumers |
|---|---|
| HeroRecruited | HeroManager → GameManager start subscription |
| HeroPartyWiped / EnemyPartyWiped | Party managers → GameManager; enemy UI also refreshes progress on enemy wipe |
| EnemyPartySpawned | EnemyManager → enemy menu/list and progress presentation |
| EnemyDefeated | Enemy → EconomyManager reward and HeroManager kill quip |
| DamageResolved / HealingResolved / StatusActivated | Combat/actor/status paths → DamageNumbersService |
| BossSpawned / BossDefeated | GameManager → DialogueCoordinatorService |
| HeroInspect / EnemyInspect / TarotCardInspect | Interaction controls → detail menus |
| HeroLeveledUp | Hero → hero detail refresh |
| TarotCardEquipped | Available signal → TarotMenu equip presentation |
| CharacterSizeChanged | GameSettings → hero/enemy managers resize live objects |
| ToggleGameVisibility | Settings UI → HideBehavior |
| GameStarted, GameOver, GameStateChanged, WaveCompleted, LevelCompleted, ZoneCompleted, StatusExpired, DialogueToggled | Published notifications; existence does not imply every notification has a runtime consumer. |

ActionStat<T> is a separate local observation mechanism: assigning Value fires OnValueChanged. Actor health/stamina/level and economy balances use it. This supports per-object UI updates without using global combat signals.

## UI, dialogue, loadouts and platform

Menus use ToolkitView to mount named VisualTreeAssets from the content catalog. Menu receives GameManager; specialised menus receive additional managers. Recruitment reads RecruitList and invokes HeroManager; hero details observe inspection/level changes; enemy menu observes spawn/wipe; settings invokes GameSettings and visibility signals. Actor presentation also includes existing TMP/uGUI components and canvases. Thus UI Toolkit and component-based actor presentation coexist.

DialogueCoordinatorService translates level-authored dialogue into Core dialogue lines with localization keys and English fallbacks. It filters hero replies against current party classes. DialogueBox subscribes to Queue.CurrentChanged and presents the queue, with an optional EnglishLocalizationCatalog.

Core loadout types implement effect definitions, item/affix catalogs, collections, modifier loadouts, party tarot loadouts and active effect state. ScriptableObject item/tarot assets and LoadoutAuthoring convert authored definitions into these Core types. The current TarotMenu keeps its own equipped-card list and presentation (up to four distinct cards); its equip path does not instantiate a PartyTarotLoadout or apply combat modifiers. TarotCardHolder likewise displays a card. These model capabilities should not be read as proof of an active end-to-end equipment effect pipeline.

TransparentWindow chooses WindowsOverlayWindowAdapter in Windows standalone builds and NullOverlayWindowAdapter elsewhere. It tests UI Toolkit picking every frame and toggles native click-through through IOverlayWindowAdapter. OverlayLifecycle bootstraps a persistent host before scenes, runs in the background, records UTC activity in PlayerPrefs and publishes clamped CatchUp intervals on resume/start. That event alone does not apply offline combat or progression rewards.

## Authored content and scene boundaries

EditorBuildSettings enables `Assets/Resources/Art/Scenes/SampleScene.unity`. RuntimeContentCatalog is loaded from Resources by name and supplies UI trees, panel settings, settings defaults, recruit list, damage-number prefab, VFX settings and zones. Zones reference levels; levels supply normal/boss waves and dialogue; waves reference enemy prefabs. RecruitList references hero prefabs; HeroData/EnemyData supply actor attributes, base stats and ability templates. Actors require serialized animation/sprite/presentation configuration, and party managers require slot transforms through their position services.

This document verifies source dependencies and the build-scene entry, but does not enumerate or validate every serialized prefab GUID, component attachment, service instance, ability asset flag or scene override. Consequently both ability implementations are shown as supported code paths; their exact distribution across shipped content requires a separate asset inventory. Initialization success and animation timing were not exercised in Play Mode for this documentation pass.

## Source map

* Coordination: `Assets/Scripts/Managers/` (GameManager, LevelManager, HeroManager, EnemyManager, EconomyManager, GameSettings and services).
* Actors: `Assets/Scripts/Actor.cs`, `Heroes/Hero.cs`, `Enemies/Enemy.cs`, `Adapters/CombatantStateFactory.cs`.
* Ability paths: `Assets/Scripts/Abilities/Abillity.cs`, `AbilityAuthoring.cs`, hero/enemy subclass folders.
* Commands/signals/status: `Assets/Scripts/EventBus/CombatEvents.cs`, `StatusEffectHandler.cs`, `HeroBuffHandler.cs`; `Core/Signal.cs`.
* Pure models: `Assets/Scripts/Core/CombatRuntime.cs`, `ModifierSystem.cs`, `ProgressionRuntime.cs`, `LoadoutSystem.cs`, `DialogueRuntime.cs`, `PartyRetirement.cs`.
* Content: `Assets/Scripts/Content/RuntimeContentCatalog.cs`, `Heroes/HeroData.cs`, `Enemies/EnemyData.cs`, `Level/`, `Items/`, `Tarot/`.
* Presentation: `Assets/Scripts/Menus/`, `UI/ToolkitView.cs`, `Utility/`, `Managers/DamageNumbersService.cs`.
* Platform: `Assets/Scripts/Platform/` and `Platform/WindowsOverlay/`.
* Existing verification suites: `Assets/Tests/EditMode/` and `Assets/Tests/PlayMode/` cover combat, ability pipeline, progression, loadouts/dialogue, platform and bootstrap behaviour. Tests were not run because this change only adds documentation.
