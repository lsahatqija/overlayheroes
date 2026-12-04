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

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

