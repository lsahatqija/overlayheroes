# Target Architecture and Migration Strategy

Status: provisional. Final boundaries depend on decisions recorded in
`open-questions.md`.

## Design objectives

1. Make new heroes, enemies, abilities, status effects, tarot cards, items,
   levels, and zones local additions rather than edits to central switches.
2. Keep authored content in ScriptableObjects while moving mutable runtime state
   into ordinary C# objects.
3. Make combat and progression rules testable without loading a Unity scene.
4. Preserve current prefabs, ScriptableObject assets, and GUIDs during migration.
5. Use InitArgs at the Unity composition boundary without injecting broad
   manager objects throughout the domain.
6. Keep presentation replaceable and prevent UI concerns from controlling game
   validity.
7. Preserve direct Inspector authoring for hero, enemy, ability, targeting,
   position, tarot, item, level, and zone content.
8. Support an always-running desktop overlay and versioned endless NG+ saves.

## Proposed dependency direction

```text
Unity Presentation / Platform Adapters
                |
                v
Application Use Cases and Coordinators
                |
                v
Pure Domain Model and Rules

ScriptableObject Content Adapters ---> Domain definitions/factories
InitArgs Composition Root ----------> Unity adapters/application services
```

The domain must not reference MonoBehaviour, GameObject, Transform, Resources,
TextMeshPro, Animator, Time, or the static event bus.

## Proposed modules

### Core

Small shared primitives: identifiers, result types, clocks, random-source
interfaces, typed signals, collections, and guard utilities. Avoid a generic
dumping-ground `Utility` module.

### Combat domain

- `CombatantState`: health, stamina, alive/targetable state, base stats, current
  stats, attributes, faction, and slot.
- `Battle`: combatants, battle phase, tick/update, and outcome.
- `AbilityRuntime`: owner, cooldown, resource cost, and execution state.
- `TargetingRule`: first, last, random, lowest health, adjacent, all, or composed
  filters.
- `CombatEffect`: damage, healing, stamina change, status buildup, modifier,
  dispel, summon, or presentation cue.
- `CombatResolver`: authoritative damage/heal/critical/dodge/resistance rules.
- `StatusController`: active instances, buildup meters, stacking policy, ticking,
  expiry, and reversible modifier handles.

The fixed-slot nature of combat should be explicit. “Front” and “back” are slot
queries, not world-distance or movement queries. Each side has four permanent
roster slots and four optional summon-only slots interleaved between them. Slot
transitions may be animated, but animation never determines simulation state.

Ability selection should be represented by an `IAbilitySelectionPolicy`. The
initial policies are tactical scoring with weighted-random fallback and pure
weighted random. A global setting selects which modes are allowed: tactical plus
fallback, or weighted-random only. Each hero/enemy definition selects tactical
or weighted behavior, subject to that global restriction.

Tactical scoring is actor-scoped through reusable behavior-profile assets. A
profile owns an ordered list of considerations with a tunable scalar weight per
entry:
expected damage, expected healing, kill potential, status vulnerability,
stamina, slot/target position, cooldown, boss priority, party composition, and
future considerations. Actor definitions may override profile entries.
Every consideration contributes to the total score; list order is used only for
deterministic tie-breaking. Ability definitions expose facts used by evaluators;
they do not choose the actor's overall AI policy. Provide reusable default role
profiles including Tank, Healer, Assassin, Summoner, and Boss.

Weighted-random selection is also actor-scoped. The actor/loadout supplies the
relative selection configuration for its available abilities. This avoids
embedding global AI behavior inside individual ability assets.

When tactical scores are tied or all zero, weighted random selects the action.
The global weighted-only mode bypasses tactical evaluation for every actor,
including definitions that normally request tactical behavior.

### Summons

Summons are full combatants: they can have health, stamina, abilities, statuses,
levels, views, and HUD state. Each of the four permanent slots has one adjacent
summon slot, producing eight ordered positions per side. A summoner may occupy
multiple summon slots through multiple minions.

Summon definitions configure their termination conditions independently:

- killed normally;
- lifetime timer expires;
- summoner dies.

Any combination may be enabled. A summon ability is ineligible when insufficient
summon slots are available. Enemy wave completion requires every living enemy
combatant, including summons, to be resolved. Summon membership and targetability
therefore belong to the authoritative battle roster rather than a visual list.

Placement searches the summoner's adjacent summon slot first, then free slots by
increasing slot distance. Summons inherit the summoner's level and may not summon
additional units. A summon configured to terminate with its summoner receives
lethal domain damage so ordinary death events, cleanup, and visuals still run.

Summon abilities may select among multiple summon definitions. Killed enemy
summons grant Essence and trigger normal enemy-kill reactions; allied summon
deaths trigger normal ally-death reactions. Any remaining summons are removed at
wave completion so they never leak into the next encounter.

### Content definitions

Retain existing ScriptableObjects as serialized authoring assets, but make them
definitions rather than runtime actors.

- `HeroDefinitionSO` and `EnemyDefinitionSO`
- `AbilityDefinitionSO`
- `StatusDefinitionSO`
- `TarotDefinitionSO`
- `ItemDefinitionSO`
- `ZoneDefinitionSO`, `LevelDefinitionSO`, and `WaveDefinition`

Definitions are converted into fresh runtime objects through factories. Avoid
runtime service injection into ScriptableObjects.

If non-programmers must author effects, abilities/cards/items should share a
composable effect pipeline. For example, an ability definition can specify one
targeting rule and an ordered list of effect definitions. Custom code remains
possible through new effect strategy types without creating a monolithic enum
switch.

Definitions must remain easy to edit through the Inspector. Use custom
inspectors/property drawers only where they improve validation or readability;
do not replace simple serialized fields with opaque generated data. Stable
content IDs should be separate from display names and asset filenames.

### Application layer

Use-case-oriented services coordinate domain work:

- `GameFlowCoordinator`
- `EncounterProgressionService`
- `BattleSession`
- `PartyService`
- `RecruitmentService`
- `HeroProgressionService`
- `EconomyService`
- `LoadoutService` for tarot and items
- `DialogueCoordinator`
- `SaveGameService`

These may publish typed notifications, but operations with a clear owner should
prefer direct method calls and returned results.

The save system uses one profile with automatic checkpoints after recruitment,
leveling, loadout/inventory mutations, completed-wave/level transitions, NG+
transitions, settings changes, and graceful application exit. Critical saves
should be atomic. The resumable combat checkpoint is the last completed wave;
do not serialize an exact in-progress battle. Maintain one rolling primary save
and create no more than one periodic backup per running calendar day.

### Unity adapters

- `CombatantView` owns Animator, sprites, VFX anchors, and world/UI references.
- `BattleRunner` advances the battle using an injected clock.
- Presenters bind application state to uGUI views.
- Factories instantiate prefabs and associate them with domain combatant IDs.
- `WindowsOverlayWindow` contains Win32 calls behind an `IOverlayWindow` API.
- A no-op/editor implementation makes overlay behavior safe in the Editor.
- A future `MacOverlayWindow` can implement the same contract if macOS overlay
  behavior proves feasible. No Linux or console abstraction work is planned.

### UI Toolkit presentation

UI Toolkit is the destination runtime UI. Do not translate each Canvas prefab
literally. First establish:

- one or more runtime `PanelSettings` assets;
- shared design tokens and base USS styles;
- reusable custom elements for bars, cards, status meters, tooltips, and panel
  chrome;
- feature-local UXML/USS/C# presenter folders;
- typed view models/snapshots supplied by the application layer;
- explicit input and focus rules appropriate to a click-through overlay.

Unity 6 runtime binding can bind ordinary C# objects, so application snapshots
can remain the UI data source without turning runtime state back into
MonoBehaviours or ScriptableObjects. Prefer one-way bindings for read-only HUD
state and command callbacks for mutations.

Migrate one vertical slice at a time while uGUI and UI Toolkit coexist. A good
first slice is a read-only HUD/status panel; recruitment, hero detail, tarot,
items, dialogue, and settings follow after binding and interaction conventions
are proven. Actor/world-space presentation may remain GameObject-based where UI
Toolkit is not a natural fit.

Because combatants occupy fixed overlay slots, hero/enemy health, stamina, and
status displays will become screen-space UI Toolkit elements projected from the
actor's current visual position rather than child Canvases attached to actor
GameObjects. This supports future animated slot transitions. This
should be prototyped before removing the existing HeroCanvas/EnemyCanvas so
visual tracking, click-through behavior, and scaling can be validated.

Inventory and equipment require pointer-based drag-and-drop manipulators with
keyboard-accessible alternatives. Dialogue becomes a UI Toolkit presentation
over a coordinator that pauses simulation and advances or skips one line at a
time. Localization remains a later phase; new interim authored/generated text
uses English and receives stable localization keys immediately.

Player-activated tarot/item effects populate a dynamic hotbar only during active
combat. Hotbar actions support cooldowns, charges, mouse activation, and
configurable keyboard shortcuts. Dialogue pauses every simulation clock (combat
actions, cooldowns, statuses, summon lifetimes, progression, and
gameplay-relevant VFX timing) plus actor/character animation, while allowing
dialogue and general UI animation to continue.

UI Toolkit migration has a visual-parity acceptance criterion. UXML/USS should
reproduce the existing layout, typography, colors, imagery, animation intent,
and interaction behavior before the corresponding uGUI panel is retired. A
visual redesign must be planned and reviewed separately.

Before migrating each panel, capture reference screenshots at supported target
resolutions and interaction states. Treat these as formal visual-parity evidence
alongside functional UI tests.

### Composition

Implement `EntryPoint` as the explicit composition root. InitArgs should create
and connect Unity adapters and application services. Prefer interfaces or narrow
facades at boundaries; domain objects should be constructed normally and should
not know InitArgs exists.

## Events and messaging

Replace `GameEvent + object` incrementally.

- Commands: direct typed calls such as `RecruitHero(HeroDefinitionId)`.
- Queries: read-only interfaces or snapshots.
- Domain events: immutable typed records such as `CombatantDamaged`.
- UI notifications: typed signals owned by the relevant session/service.

Subscriptions must return a disposable handle or otherwise have explicit
ownership. This removes lambda-unsubscribe errors and makes teardown testable.

## Shared modifier model

Tarot cards, items, buffs, and status effects should share a modifier/effect
foundation rather than four unrelated systems.

A modifier instance should contain:

- source ID and owner/target IDs;
- operation (add, multiply, override, clamp, trigger);
- stat/effect target;
- duration or persistence scope;
- stacking group and stacking policy;
- stable handle used for exact removal.

Derived stats should be recalculated from base values plus active modifiers, or
modifiers should be applied through reversible handles. Never restore a modifier
by dividing the current value; overlapping effects make that incorrect.

Tarot applies party-scoped modifiers/triggers. Items use the same machinery with
a hero-scoped target and inventory/equipment ownership.

Tarot cards are a fixed, fully authored catalog. Game events unlock cards into
an unlimited retained collection; cards cannot be destroyed, and their effects
apply to the whole hero party.

Status reapplication uses no fixed stack cap. A successful reapplication
refreshes duration and adds a diminishing percentage to combined damage. While
a status is active, both its buildup threshold and effective resistance grow
multiplicatively, creating a soft application limit rather than a hard stack
count. The multiplier derives from the target's stat spread. Exact formulas must
remain data-authored and testable.

Each status type owns one shared diminishing-damage factor. Successful
reapplication resets remaining duration to the base duration rather than adding
time, keeping expiry predictable.

Presentation retains one buildup meter per status and displays one icon per
active stack above it without collapsing to a numeric badge. UI stack count is
a projection of domain state, not a separate counter.

Tarot and items support passive modifiers, automatic triggers, and explicit
player-activated effects. The activation model remains separate from an actor's
autonomous ability-selection policy.

Items are runtime instances generated from authored base, rarity, prefix/affix,
and suffix definitions. Save data stores stable definition IDs, generated rolls,
and instance IDs rather than serializing Unity asset references directly.

Items enter the inventory only as enemy loot. Inventory is a capacity-limited
grid with stable item instance IDs. Favorite state is persisted. Destroying an item returns a
calculated amount of Essence. `Destroy All` operates only on non-favorites and
must show the number of items and total Essence before confirmation; the save
transaction must be atomic so partial destruction cannot occur.

Inventory capacity is fixed at 12 and each hero has exactly two equipment slots.
When inventory is full, new drops enter a pending-loot list rather than being
lost. The player may replace existing items or clear pending loot, converting
all cleared items to Essence. Destruction value combines authored base value,
rarity, affix quality, and progression level.

## Encounter state machine

Create one authoritative progression model:

```text
Zone
  -> Level
     -> authored easy opening wave
     -> zero or more randomized waves from an authored pool
     -> authored final wave
     -> level complete
  -> boss level (unique authored boss wave + dialogue)
  -> zone complete
Final zone
  -> congratulations/dialogue/unlocks
  -> NG+ cycle
  -> retain overall progression and increase scaling indefinitely
```

Exact transition rules must be confirmed. Once confirmed, one state machine
owns indices and emits transition facts. Game flow may react to those facts but
must not increment the same counters independently.

The number of randomized intermediate waves remains authored per Level
ScriptableObject, and a wave entry may repeat. Only designated boss levels have
boss enemies/dialogue; terminology in the current `bossWave` fields should be
migrated carefully so ordinary authored final waves are not misclassified.

The migrated content model names an ordinary level's last authored encounter
`FinalWave`; `BossWave` is reserved for a designated boss level.

NG+ must use an explicit run/cycle model rather than resetting and inflating
scene-owned counters. Save data should record at least schema version, cycle,
overall progression, currencies, roster/progression, unlocks, inventory, tarot,
settings, and the last valid checkpoint. Exact retained values remain a product
decision.

Confirmed persistence across an NG+ lap includes roster, hero levels, Essence,
tarot, items, unlocks, zone access, and statistics. Enemy levels increase for
the new lap. The long-term difficulty index will combine completed levels,
average party level, NG+ cycle, and an explicit scaling value; its formula and
curves remain undecided.

## Determinism decision analysis

Determinism is not required merely because the game is single-player, but it is
highly valuable for this project.

### Benefits

- A supplied seed lets balance tools simulate thousands of battles and compare
  AI policies fairly.
- Failing combat tests can be reproduced exactly.
- Save/resume can preserve an in-progress battle without recording every visual
  detail.
- Tactical scoring versus weighted-random selection can be A/B tested against
  identical encounters.
- Endless NG+ scaling is easier to validate for overflow and pacing.
- Future replay/debug traces become possible without changing the domain model.

### Costs

- All combat randomness must flow through an injected random source rather than
  `UnityEngine.Random`.
- Combat time must come from a simulation clock rather than scattered
  `Time.deltaTime`, coroutines, and animation callbacks.
- Collection iteration and tie-breaking rules must be stable.
- Visual effects and animation may remain nondeterministic, but they must not
  feed results back into combat.
- Cross-version replay compatibility is expensive and should not be promised
  unless explicitly needed.

### Recommendation

Build deterministic combat under an explicit seed and simulation clock, but do
not promise player-facing replays or cross-version deterministic compatibility.
This captures testing, simulation, save/resume, and AI-comparison benefits at a
reasonable cost. Rendering and overlay presentation remain nondeterministic
observers of the simulation.

Deterministic does not mean non-random. Random items, cards, affixes, targets,
and ability outcomes remain supported; their random draws come from explicit
seeded streams. Separate streams should be considered for combat decisions,
loot generation, and presentation so cosmetic randomness cannot alter combat.

The simulation clock freezes during Windows sleep/lock and resumes without
catch-up. This matches the decision that progression occurs only while the game
is actively executing, even if its overlay is unfocused or click-through.

## Proposed source layout

Names are illustrative and should be finalized with namespace decisions.

```text
Assets/OverlayHeroes/
  Core/
    Runtime/
    Tests/
  Combat/
    Domain/
    Application/
    Content/
    Unity/
    Tests/
  Progression/
  Recruitment/
  Loadouts/
  Dialogue/
  Economy/
  Presentation/
  Platform/WindowsOverlay/
  Bootstrap/
  Content/
```

Each major runtime module should receive an asmdef. Editor tooling and tests
must have separate Editor/Test assemblies. Vendor assets should remain outside
first-party namespaces and assemblies.

## Migration plan

### Phase 0 — Baseline and safety rails

- **Status: complete (2026-11-13).** Resume at Phase 1.
- [x] Record supported build targets and produce a Windows x64 player build.
- [x] Add EditMode characterization tests for stat scaling, damage, healing,
  targeting, status buildup, wave progression, and XP spending.
- [x] Add a minimal PlayMode smoke test for scene bootstrap, the recruitment
  surface, and runtime access to authored zone/wave content.
- [x] Capture representative balance values and deterministic formula
  checkpoints. Full seeded battle traces are deferred to Phase 3 because the
  legacy runtime has no injectable random source, clock, or trace sink.
- [x] Capture overlay UI references at 1920x1080 and 1280x720.
- [x] Fix only correctness blockers that prevent reliable characterization.

Exit criterion: reproducible build and tests describing current intended
behavior, including explicitly accepted quirks.

### Phase 1 — Compilation boundaries

- **Status: complete (2026-11-13).** Resume at Phase 2.
- [x] Introduce first-party namespaces and asmdefs.
- [x] Remove runtime imports of UnityEditor and NUnit required for the Phase 0
  player build.
- [x] Remove runtime Visual Scripting and unused framework imports.
- [x] Create separate Runtime, Editor, and Tests assemblies.
- [x] Add baseline validation for missing script references and required authored
  content.
- [x] Add validation for duplicate content IDs and Resources assumptions.

Exit criterion: clean Editor and player compilation with assembly dependency
rules preventing presentation/platform code from entering the domain.

### Phase 2 — Typed contracts and lifecycle cleanup

- **Status: complete (2026-11-13).** Resume at Phase 3.
- [x] Introduce typed events alongside the existing EventBus.
- [x] Move one feature slice at a time and bridge legacy events temporarily.
- [x] Give every subscription explicit ownership and disposal.
- [x] Remove managers that exist only to route already-targeted messages.

Exit criterion: combat-critical flows no longer depend on `Action<object>`.

### Phase 3 — Extract combat runtime

- **Status: complete (2026-11-13).** Resume at Phase 4.
- [x] Introduce pure runtime stats, combatant state, clock, and random interfaces.
- [x] Adapt current Hero/Enemy MonoBehaviours as views over domain combatants.
- [x] Move damage, healing, stamina, regeneration, death, and targetability into
  the resolver/domain.
- [x] Keep old ScriptableObjects through adapter factories.
- [x] Add reproducible seeded battle traces using the new random source, clock,
  and trace sink.

Exit criterion: a headless test can simulate a battle without GameObjects.

### Phase 4 — Ability and status pipeline

- **Status: complete (2026-11-13).** Resume at Phase 5.
- [x] Separate targeting, conditions, costs, cooldowns, effects, and VFX cues.
- [x] Provide a manual recreation path for legacy hero and enemy abilities using
  the composed authoring system; legacy subclasses are temporary compatibility.
- [x] Replace direct stat mutation with modifier handles and explicit stacking.
- [x] Add content validation and deterministic tests for the authored pipeline.

Exit criterion: a new conventional ability can be authored by composing existing
targeting/effect assets; custom abilities require only a focused strategy.

### Phase 5 — Progression and economy

- **Status: complete (2026-11-16).** Resume at Phase 6.
- [x] Replace duplicate level/game progression paths with one state machine.
- [x] Make XP spending atomic: validate and spend inside one application operation.
- [x] Rename the shared XP currency to **Essence** throughout domain and UI while
  preserving serialized migrations.
- [x] Separate encounter state, persistent campaign state, and presentation delays.
- [x] Introduce versioned save DTOs once persistence requirements are confirmed.
- [x] Model NG+ cycle and unbounded scaling explicitly; use numeric caps or a
  large-number representation before ordinary numeric types can overflow.

Exit criterion: progression can be tested through all zone/level/boss boundaries
without waiting for coroutines.

### Phase 6 — Tarot, items, and dialogue

- **Status: complete (2026-11-16).** Resume at Phase 7.
- [x] Build tarot on the shared effect/modifier system and establish validated
  base-item, affix, and catalog authoring for items.
- [x] Defer runtime item generation, loot ownership, and per-hero equipment to
  a later item-system phase.
- [x] Move dialogue selection and queuing into a coordinator; keep the view
  limited to display, advance, and skip.
- [x] Add localization keys instead of using authored display text as identifiers.

Exit criterion: tarot and items are additive modules, not branches inside Actor
or manager classes.

### Phase 7 — UI Toolkit and platform hardening

- **Status: in progress (UI Toolkit migration complete 2026-11-16).**
- [x] Create PanelSettings, shared USS tokens, reusable elements, and binding
  conventions, then migrate uGUI panels by vertical slice.
- [x] Convert polling UI to event-driven presenters.
- [ ] Separate corpse/effect timing from domain membership and targetability.
- [ ] Isolate transparent-window behavior behind a Windows adapter.
- [ ] Keep the overlay progressing while unfocused and define suspend/resume
  catch-up semantics for sleep, lock, and application restart.
- [ ] Reduce or replace string-based Resources loading with serialized catalogs
  or Addressables if project scale justifies it.

Exit criterion: UI and overlay changes do not change combat behavior.

### Phase 8 — Remove compatibility layer

- **Status: not started.**
- [ ] Delete the legacy EventBus and obsolete manager APIs after all callers move.
- [ ] Remove temporary adapters and migrate remaining serialized fields safely.
- [ ] Run full content validation, regression tests, and target builds.

## Change-management rules

- Do not combine balance changes with architectural moves.
- Do not rename/move serialized types and fields without migration attributes or
  an asset migration step.
- Keep every phase reviewable and playable.
- Prefer vertical slices over replacing an entire layer at once.
- Add tests before fixing a discovered behavior unless the behavior prevents the
  test harness from running.
- Measure Resources/Addressables needs before introducing a new asset system.

## Success metrics

- New basic ability: definition/composition only, no central switch edits.
- New status: localized definition/strategy plus tests, no Actor modification.
- New tarot/item: shared modifier pipeline, no combat-manager modification.
- Headless battle simulation completes deterministically under a supplied seed.
- All subscriptions are owned and released.
- Domain and application assemblies contain no UnityEngine references except
  intentionally chosen math/value packages.
- A player build and the smoke-test suite run at every milestone.
