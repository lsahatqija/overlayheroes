# 16 — Migration gate and architecture updates

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 08, 12, 14, 15.

## Scope

Verify end-to-end replacement and retire superseded paths only after evidence exists.

## Implementation notes

Audit callers, serialized references, ability assets, modifiers and static subscriptions. Update architecture descriptions/UML. Record behaviour classifications, rollback, content validation, player build and UX evidence.

## Acceptance criteria

Clean compilation and relevant suites; Windows build; no gameplay timing controlled by animation; no stale encounter/mode work; approvals recorded accurately.

## Verification and boundaries

Resolve the seven legacy combat EditMode failures recorded in [Step 11 verification](11-encounter-lifetime.md#verification-on-unity-6000326f1). Rerun both suites and retain the passing Init Args startup coverage from [Step 15](15-bootstrap.md#verification-on-unity-6000326f1).

Recruit→fight→level-up→dialogue→death→progress→restart; death in windup, modifier preservation, pending-spawn defeat, duplicate completion and scene reload. No saves, new modes, AI, equipment or curve redesign.

## Integration audit

- The seven EditMode failures came from setup that predated explicit actor readiness. Fixtures now provide ready actors and a seeded resolver with a manual clock. The original assertions for armor, typed damage, target-scoped healing, status resistance, ability scaling and effective restoration are preserved.
- Removed the unreferenced `GameManager.LevelCompleted(object)` and `ZoneCompleted(object)` logging shims. Typed progression signals are still emitted by the campaign. The build scene's orphaned `AddXP` button event had a null target and was removed. Scene and script GUIDs, authored abilities, prefabs and balance values were preserved.
- Cast execution and interruption use the actor combat clock. The campaign checks the encounter ID at spawn and completion, and the timed death-presentation expiry checks its owning encounter before completing a wipe. The lifecycle audit covered actor, roster, dialogue and view subscription disposal and the overlay's catch-up subscription.
- [Current runtime ownership](../Architecture/actor-encounter-runtime.md) records the integrated composition, combat and encounter boundaries. The original architecture audit remains useful as a baseline.

## Verification on Unity 6000.3.26f1

- Clean compilation and all 82 EditMode tests passed, including the seven repaired characterizations.
- All 38 PlayMode tests passed. The four authored-scene checks now run by default and cover recruitment, paid leveling with an active modifier, defeat during scheduled spawn, death during cast windup, and returning to a ready menu after scene reload. Isolated campaign tests cover wave progression, dialogue pause and resume, duplicates, stale encounter work, and mode replacement. Startup failure and retry coverage from Step 15 passed.
- Content validation found zero errors and two existing duplicate zone-order warnings.
- Windows x64 player build succeeded at `Builds/Phase16/OverlayHeroes.exe` with zero build errors and warnings.
- This step changes no presentation layout. The latest Game-view verification remains the [Step 15 overlay check](15-bootstrap.md#verification-on-unity-6000326f1).

The retirement is limited to the two unused methods and one orphaned serialized event. Roll back the runtime cleanup by restoring those methods and the scene event from the pre-integration revision. The fixture updates and architecture notes can be reviewed independently.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

