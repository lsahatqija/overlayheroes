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

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

