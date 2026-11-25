# 06 — Owned casts and locked targeting

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 02, 05.

## Scope

Introduce accepted/pending/executed/cancelled cast state owned by actor execution. Gameplay time, not animator timing, controls windup/effect/recovery.

## Implementation notes

Capture locked targets and actual paid cost on acceptance. Adapt composed and subclass abilities to one execution/cancellation contract. Revalidate locked targets without retargeting. Resolve multi-target policy before implementing dependent behaviour.

## Acceptance criteria

Each cast completes once. Invalid targets miss; cancellation refunds half the actual cost once and sets remaining cooldown to one second. Healing/damage notifications report actual applied outcomes.

## Verification and boundaries

Target death/removal, owner death, zero cost, refund cap, repeated cancellation, cooldown below/above one second and actual healing. Multi-target rule is an open gate.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

