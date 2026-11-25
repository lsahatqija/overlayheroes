# 12 — Dialogue combat blocking

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 06, 07, 11.

## Scope

Dialogue blocks combat and automatically advances after a fixed delay defined in Constants.

## Implementation notes

Coordinator owns auto-advance using time that continues while combat is blocked; remove random view-owned 5–7-second delay. Freeze combat execution/cooldowns/statuses/regeneration without catch-up. Release only dialogue-owned block on completion/skip/teardown. Separate boss selected from actually spawned facts.

## Acceptance criteria

Support optional hero-to-hero dialogue during the longer between-level rest. Do not invent mandatory conversations or content-selection policy. Rest dialogue pauses gameplay exactly like boss dialogue: attacks, cast timers, cooldowns, status timers, regeneration and the rest countdown stop. Dialogue advances on its independent clock. Completion/skip resumes the remaining rest time without catch-up, extending wall-clock downtime. Test a conversation near rest expiry, skip, and mode teardown; no stranded block or duplicate next-wave activation.

Queued lines hold the block continuously; dialogue completes even while blocked or view absent; combat resumes safely.

## Verification and boundaries

Multi-line queue, skip/manual advance, reset, destroyed view and other active blocks. Constant value needs selection; preserve manual advance/skip.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

