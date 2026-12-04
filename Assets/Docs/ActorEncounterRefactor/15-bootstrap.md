# 15 — Explicit composition and readiness

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 03, 09, 14.

## Scope

Use DI for references and explicit initialization for readiness.

## Implementation notes

Resolve each roster manager only after Init Args can supply `GameSettings` and its corresponding scene-registered spawn-position service. Defer resolution when those providers are unavailable, including in isolated test scenes.

Have `EntryPoint` validate the catalog and spawn slots, initialize runtime settings, initialize the roster and other gameplay services, and check presentation bindings before activating the initial mode. Use validated enemy-slot capacity for encounter validation. Guard repeated initialization and subscription ownership.

Place `EntryPoint` in the existing game scene as the startup owner. Keep Init Args responsible for service creation and reference injection. Keep the overlay available during startup, failure, retry and mode changes. Bind each spawned actor's sprite and animator before admitting it to gameplay.

On startup failure, show a message in the overlay and offer Retry and Quit. Retry runs startup in place and must leave at most one set of subscriptions and one active mode. Recruitment, loading a campaign and combat remain gated until startup succeeds.

## Acceptance criteria

Mode cannot start before required dependencies are ready; Start order is incidental.

## Verification and boundaries

Supply test-owned settings and spawn-position stubs explicitly in isolated tests. Exercise real Init Args wiring in the game-scene smoke tests. Verify varied activation order, missing catalog or slots, and repeated bootstrap and retry in PlayMode. No generic dependency-graph framework or settings persistence.

The inactive authored HeroManager, EnemyManager and LevelManager roots were removed after verifying that GameManager receives all three instances from Init Args' Global Services container. Both scene smoke tests passed after removal. Full PlayMode passed 32 of 33. Temporary timeout diagnostics confirmed that the failing HeroManager and EnemyManager instances belong to Global Services in the test run. Their spawn-position services are authored in the game scene, which is unavailable at test startup.

## Verification on Unity 6000.3.26f1

- Compilation passed. `EntryPoint` now creates the roster managers through Init Args with explicit settings and spawn-position arguments and registers them for the game scene. The isolated actor fixture supplies its own dependencies.
- Full PlayMode passed 34 of 34. The former Init Args failure cleared. The scene retry regression covers absent catalog data, missing slots, inactive spawn providers, direct gameplay calls before readiness, repeated retry, and an authored hero's sprite and animator after startup.
- EditMode passed 75 of 82 and reproduced the seven legacy combat characterization failures. Authored content validation reported zero errors and two duplicate zone-order warnings.
- Inspected the Retry and Quit panel in the Game view with the existing overlay visible.
- Windows x64 player build succeeded at `Builds/Phase15/OverlayHeroes.exe` with zero build errors and warnings.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

