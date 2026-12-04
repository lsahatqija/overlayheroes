# Current Architecture Audit

This audit records the pre-refactor baseline. See the [actor and encounter runtime](actor-encounter-runtime.md) for current ownership and dependency flow.

## Executive summary

Overlay Heroes is functional, but its main extension points are coupled to the
current scene, managers, global events, and Unity lifecycle. Adding cards,
items, status effects, targeting rules, or new progression behavior will tend
to require editing central classes and coordinating several implicit event
contracts.

The core issue is not the number of managers. It is the absence of clear
boundaries between:

1. authored content (ScriptableObjects),
2. mutable runtime state,
3. combat and progression rules,
4. Unity scene/prefab presentation, and
5. cross-feature coordination.

The project currently compiles cleanly in the open Unity 6000.3.26f1 Editor.
There are no first-party automated tests or first-party assembly definitions.
Only `SampleScene` is enabled in Build Settings.

Confirmed product constraints now include an always-on desktop overlay,
Windows-only launch scope, passive/unfocused progression, four permanent party
slots plus up to four interleaved summon slots, and endless NG+ scaling. These
requirements make simulation time, suspend/resume behavior, persistence, and
stable slot identities architectural concerns rather than presentation details.

## Current system map

### Bootstrap and dependency injection

- InitArgs is embedded under `Packages/com.sisus.init-args`.
- Services use `[Service]` and generic InitArgs base classes.
- `GameManager` initializes `LevelManager`, `HeroManager`, `EnemyManager`, and
  `EconomyManager` manually after injection.
- `EntryPoint` describes a desired composition root but is empty.
- `Actor` receives four managers directly, so every combatant knows orchestration
  and progression services even when it only needs targeting or combat context.

This is service injection, but not yet a strong dependency boundary. Concrete
manager types flow into actors, menus, and ScriptableObjects.

### Combatants

`Actor` is a large MonoBehaviour that combines:

- mutable health, stamina, attributes, and stats;
- autonomous ability selection and cooldown coroutines;
- damage, healing, death, regeneration, and stamina recovery;
- animation and sprite state;
- mouse-hover rendering;
- visual-effect timing;
- manager references and event publication.

`Hero` and `Enemy` add data initialization and faction-specific lifecycle
behavior. Their definitions live in `HeroData` and `EnemyData` ScriptableObjects.
Runtime ability state is created by cloning authored Ability ScriptableObjects.

### Abilities

Every concrete ability is a ScriptableObject subclass. It normally performs all
of the following itself:

- checks whether it may be used;
- queries a concrete party manager;
- selects targets;
- calculates or modifies values;
- publishes an untyped global event;
- starts presentation effects.

Targeting, damage, healing, status application, and VFX logic are repeated
across many classes. This makes each new ability easy to prototype but makes
system-wide rule changes expensive and inconsistent.

### Combat event flow

The static `EventBus` maps a `GameEvent` enum to `Action<object>` delegates.
Typical damage flow is:

`Ability -> EventBus -> HeroManager/EnemyManager -> Actor.TakeDamage -> EventBus -> presentation`

This provides loose references but loses compile-time payload safety, ownership,
ordering, and lifecycle clarity. Managers act as routers for damage that already
identifies its target.

### Status effects and buffs

`StatusEffectHandler` is attached per combatant but subscribes to a global
status event and filters by target. Each effect type is hard-coded into switches
for meter buildup, activation, ticks, and cleanup. Effects directly multiply
mutable stats and later divide them to restore values.

`HeroBuffHandler` is only a shell. Tarot effects are also shells. These planned
features currently lack a shared modifier/effect model.

### Encounter progression

Responsibility is split and duplicated:

- `GameManager` owns game-state transitions and reacts to party/wave events.
- `LevelManager` tracks zone, level, wave, and boss indices.
- Both classes contain progression logic and publish overlapping events.
- `EnemyManager` delays and spawns waves, then detects a wiped enemy party.

There are two apparent progression paths: `LevelManager.ProgressLevel()` and a
separate sequence driven by `GameManager.WaveCompleted()` plus
`LevelManager.ProgressWave()`. They do not maintain boss state in the same way.

### Recruitment, economy, and leveling

- `HeroManager` owns the live party and instantiates hero prefabs.
- Recruitment UI loads prefabs from a `RecruitList`, with a Resources fallback.
- `EconomyManager` owns a shared XP pool and gold.
- Level-up UI mutates the XP `ActionStat` directly.
- `Hero.LevelUpAvailable()` currently always returns `true`; affordability is
  enforced only by button interactability, not by the domain operation.

### UI and presentation

Menus subscribe directly to the global event bus and query managers. Several
views update every frame even though their source data changes discretely.
Presentation, localization strings, and game rules are frequently mixed.

The active scene contains ten roots: camera, transparent-window controller,
Canvas, EventSystem, three manager objects, hide behavior, and hero/enemy spawn
services. The Canvas contains recruitment, enemy progress, hero detail, tarot,
settings, dialogue, loading/start, and quit UI.

The current UI is entirely uGUI/Canvas based. No first-party UXML or USS files
exist. UI Toolkit is the confirmed target, so the project will need a new
PanelSettings asset, runtime theme/style foundation, reusable VisualElements,
presenter/binding conventions, and a staged coexistence period with uGUI.

### Overlay platform integration

`TransparentWindow` calls Win32/DWM APIs directly and changes click-through state
each frame. It also depends on a vendor pointer-over-UI helper. Platform policy,
window discovery, click-through rules, and Unity behavior are all in one class.

### Content loading and assemblies

- Levels, settings, effects, recruitment fallback data, and many prefabs are
  discovered through string-based `Resources` paths.
- First-party scripts have no namespaces and compile into `Assembly-CSharp`.
- Vendor assets and first-party code share the broad Assets tree, although some
  vendors provide their own asmdefs.
- Several runtime files import `UnityEditor`, `NUnit.Framework`, Visual Scripting,
  or unrelated framework namespaces without using them.

## High-priority correctness and lifecycle risks

These are not merely style concerns; they should be characterized before
structural work.

1. `Actor.Heal` uses `healInfo != null || healInfo.Target == this.gameObject`.
   This can dereference null, compares an `Actor` to a `GameObject`, and allows
   unrelated actors to process a heal.
2. Hero and enemy instances subscribe to faction-wide death events. The first
   death causes every same-faction listener to deinitialize its subscriptions.
3. `EnemyMenu` subscribes and unsubscribes with new lambda instances. Those
   delegates do not match, so the subscriptions remain registered.
4. Several other UI bindings never unsubscribe (`EnemyCanvas`, `XPText`, and
   `LevelUpButton`), creating stale references when objects are recreated.
5. `HeroBuffHandler` subscribes from a MonoBehaviour constructor and never
   unsubscribes. Unity constructors are not a safe lifecycle hook.
6. Replacing an active status effect stops its coroutine without running its
   cleanup. Direct multiply/divide stat restoration can therefore permanently
   corrupt stats or restore the wrong value after overlapping modifiers.
7. `StatusEffectApplier` passes arguments to `StatusEffectInfo` in a different
   semantic order than the constructor declares.
8. The alternate wave-progression paths disagree about wave counters and boss
   state. In the GameManager path, `ProgressWave` clamps to `maxWavesInLevel - 1`
   while `IsLastWaveInLevel` checks `>= maxWavesInLevel`, which appears
   unreachable.
9. Dead combatants remain in party lists for five seconds and many targeting
   checks use list count rather than live/targetable state.
10. `GameManager.GameOver` unsubscribes a different handler from
    `EnemyPartyWiped` than the one it subscribed.
11. Runtime scripts import editor/test namespaces. Editor compilation is clean,
    but a player build boundary should be verified before assuming build safety.
12. `TransparentWindow.Update` calls native window-style code outside the
    `!UNITY_EDITOR` block even though its window handle is initialized only in a
    player build.

## Structural risks

- **God objects:** Actor and managers accumulate rules and presentation concerns.
- **Concrete dependencies:** abilities and actors depend on full managers rather
  than small capabilities.
- **Untyped messages:** refactors can compile while payload contracts are broken.
- **Hidden ordering:** Start, InitArgs initialization, event subscriptions,
  coroutines, and delayed destruction jointly determine behavior.
- **Mutable shared models:** stats are reference types and are modified directly.
- **Content/runtime ambiguity:** ScriptableObjects sometimes define content and
  sometimes carry runtime dependencies or mutable runtime values.
- **No test seam:** rules require live MonoBehaviours, Time, Random, coroutines,
  scene objects, and global events.
- **Implicit discovery:** Resources paths and scene tags make dependencies hard
  to validate before runtime.
- **Feature silos:** status effects, future items, tarot cards, and abilities all
  need modifiers and triggers but currently have separate or missing models.

## Strengths to preserve

- ScriptableObject-authored heroes, enemies, encounters, and abilities are a
  useful content workflow.
- InitArgs can remain the composition mechanism if dependencies are narrowed.
- Hero and enemy symmetry is a good basis for a shared combatant domain.
- Fixed combat slots simplify targeting and remove navigation/physics concerns.
- Existing prefabs, scenes, and asset GUIDs contain substantial authored value.
- The project is small enough to refactor incrementally with characterization
  tests instead of replacing everything.
