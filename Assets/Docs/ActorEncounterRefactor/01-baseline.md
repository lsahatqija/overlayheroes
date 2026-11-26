# 01 — Baseline and contracts

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: None.

## Scope

Characterize death during casts, level-up with modifiers, recruitment readiness and delayed wave cancellation. Inventory scene/prefab dependencies and callers before editing.

## Implementation notes

Record actor/cast lifecycle states and ownership of pending actions, subscriptions and modifier handles. Add targeted regression cases for defects and expected behaviour for approved changes.

## Acceptance criteria

Baseline tests/build and content-validation results recorded; known failures distinguished from intended rules.

## Verification and boundaries

Existing EditMode and bootstrap PlayMode tests; no production changes in this task.

## Baseline audit at `60979bb`

| Area | Current path and dependencies | Refactor contract |
|---|---|---|
| State and modifiers | `Actor` mirrors health, stamina, alive and targetability from `CombatantState`. `Hero.UpdateStats` fills both resources and rebuilds the state. `Actor.ApplyModifier` returns a handle to that state's `ModifierSet`. `StatusEffectHandler` owns its status coroutines and modifier handles. `HeroCanvas` and `EnemyCanvas` consume the resource mirrors. Legacy ability subclasses and the composed executor both need an effective-stat audit. | Step 02 preserves the state, modifiers and handle identity across base-stat updates. Step 04 applies `LevelUpRestoration`. |
| Readiness | `SampleScene` wires the game and roster managers, recruit menu, and hero/enemy slot services. The menu reads its serialized `RecruitList`, then calls `HeroManager.AddHeroToParty`. The manager instantiates, adds, orders and publishes, while the prefab's `Hero.Start` initializes stats and clones abilities. `GameManager` listens for first recruitment to start the encounter. `EnemyManager` also inserts before `Enemy.Start` and publishes the roster after iterating the authored wave. | Step 03 commits roster membership only after initialization. Preserve prefab data, scene/slot wiring and synchronous notification semantics. |
| Cast and death | `Actor.CastAbility` starts separate busy and cooldown coroutines and charges stamina. `Ability.Use` queues the actor's animation-timed effect coroutine. `WaitForAnimationFrame` reads the prefab Animator state length and calls `ApplyEffect` after the wait. Death clears participation and managers remove membership while `PresentationExpiry` keeps the object alive for five seconds. The pending effect has no alive check or explicit cancellation in that path. | Steps 05–06 cancel owned work and apply the approved refund and cooldown once. The regression probes effect delivery at the current scheduling entry point. |
| Delayed wave | `GameManager` owns the progression `Invoke` and disposes its party-wipe subscriptions on game over. `EnemyManager` owns a second five-second coroutine and its character-size subscription. Defeat/reset does not cancel those delays. `ResetEnemies` clears current membership and destroys existing enemy objects. | Step 11 invalidates pending transitions and spawns on teardown. |

`SampleScene` is the sole enabled build scene. Its recruitment panel points to `Prefabs/Heroes/RecruitList_All.asset`, which lists the authored hero prefabs. Each actor prefab's data and controller bindings are part of the migration surface. For example, `Battlebard.prefab` links `BardData.asset` and `Animations/Characters/Hero.controller`. Enemy composition enters through `LevelManager` and the authored `ZoneSO` → `LevelSO` → `EnemyWave` asset chain.

The four desired-behavior regressions are explicit PlayMode tests in `BootstrapSmokeTests`. Select each test by name in Unity Test Runner and run it individually. Keep each explicit until its owning step verifies the fix. The test names are `RecruitmentPublishesCombatReadyHeroImmediately`, `PaidLevelUpPreservesActiveModifierAndItsHandle`, `DeathPreventsPendingAbilityEffect`, and `DefeatCancelsPendingWaveSpawn`.

## Verification on Unity 6000.3.26f1

The open checkout was locked to its editor, so the checks run in isolated project copies. The first copy compiled the runtime and both test assemblies. Its default EditMode run passed 25 tests and failed the existing content validation test. Its default PlayMode run failed both existing smoke tests and skipped all four explicit regressions. The standalone content validator reported 42 errors and zero warnings. The errors cover unavailable authored definitions and settings, unavailable zones, and missing prefab scripts. The smoke tests report no loadable zones and no recruitment component in `SampleScene`.

A shorter-path copy using the original test files from `60979bb` reproduced the same three existing failures. With the baseline tests restored, selecting all four explicitly reported four inconclusive results at recruitment setup. The tests have yet to reach their gameplay assertions. In the isolated copy, the affected script GUIDs resolve to source paths, but Unity reports no associated `MonoScript` class for `ZoneSO`, `HeroRecruiterMenu`, `Hero`, or `RecruitList`. A targeted reimport did not recover the bindings. The local metadata for `ZoneSO.cs` and `HeroRecruiterMenu.cs` matches the authored GUIDs and is ignored by Git, which is a separate clean-checkout dependency to account for in any asset repair.

The Windows x64 player build reported `Build Finished, Result: Success` and also reported missing script bindings. The player and `build.log` are in `%TEMP%/overlayheroes-verified-d246075fa58c49e495cac728292582ec`, with the executable at `Player/OverlayHeroes.exe`. The original-suite comparison and explicit regression results are in `%TEMP%/oh-35020`.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

