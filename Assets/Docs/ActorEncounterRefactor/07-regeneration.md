# 07 — Explicit activity and regeneration

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 02, 06.

## Scope

Regenerate independently of attack/busy gating. Represent normal, recovering and resting activity explicitly.

## Implementation notes

Use 1x regeneration while attacking/normal, 0.5x recovering and 2x resting for both resources; retain effective modifiers and resource caps. Dead/retired actors do not regenerate.

## Acceptance criteria

Resting means inter-encounter downtime for the hero party, not the existing stamina recovery flag. Enter/exit rest through coordinator commands; do not end it merely because stamina is full. Suppress casting throughout rest while applying 2x resource regeneration. Recovery remains an in-combat activity with 0.5x regeneration. All dialogue pauses regeneration and the rest countdown, resuming without catch-up when finished/skipped. Cover wave completion -> rest -> next encounter, full resources before rest ends, dialogue pause/resume and retirement during rest.

Equal elapsed time yields the expected restoration regardless of attack cadence. Rest and recovery cannot accidentally stack.

## Verification and boundaries

Fixed-time tests per activity, modifiers, maximum clamps and combat blocking. Preserve exhaustion thresholds unless separately classified.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

