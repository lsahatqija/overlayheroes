# 03 — Actor initialization and registration

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 02.

## Scope

Initialize actors completely before registering or publishing them. Remove reliance on Start ordering for readiness.

## Implementation notes

Prepare attributes, stats, combat state and owned ability instances; validate prefab components and slots before membership commit. Clean up failed instances and guard repeated initialization.

## Acceptance criteria

Recruit/spawn callbacks receive combat-ready actors; failure leaves no orphan or party entry.

## Verification and boundaries

PlayMode immediate state queries inside recruitment callback; malformed prefab and repeated initialization.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

