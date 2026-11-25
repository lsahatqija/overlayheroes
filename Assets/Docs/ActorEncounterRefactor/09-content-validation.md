# 09 — Prepare valid runtime wave content

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 01.

## Scope

Filter empty waves from a runtime view of the active catalog before selection, without modifying authored assets.

## Implementation notes

Validate referenced zones/levels/waves, enemy components, slots and capacity. Exclude empty ordinary entries and log asset-specific diagnostics. Return explicit content failure for all-empty levels or empty final/boss waves.

## Acceptance criteria

No empty wave is selected; no silent empty encounter deadlock. Invalid content is reported before enabling gameplay.

## Verification and boundaries

Mixed pools, null entries, all-empty levels, missing components and overflow. Skipping entire levels/bosses is not authorized.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

