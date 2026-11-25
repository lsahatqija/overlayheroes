# 05 — Atomic death and retirement

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 02, 03.

## Scope

Separate combat lifetime from corpse presentation lifetime. Make death/dismiss/reset idempotent and reason-aware.

## Implementation notes

Disable participation, cancel owned combat work, synchronize state and remove membership before completed notifications. Dispose status modifiers and actor-owned cloned ScriptableObjects. Keep visual corpse expiry independent.

## Acceptance criteria

No posthumous attacks, duplicate kill rewards or repeated wipe facts; corpses remain visible without combat membership.

## Verification and boundaries

Death during windup, repeated damage, dismissal/reset, status expiry and destruction. Never grant kill rewards for dismissal/reset.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

