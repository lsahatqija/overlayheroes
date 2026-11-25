# 11 — Encounter scheduling and cancellation

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 05, 10.

## Scope

One coordinator owns preparing/spawning/active/completed/cancelled encounter states and all pending transitions.

## Implementation notes

Remove independent EnemyManager five-second scheduling. Invalidate pending work on defeat/reset/mode stop. Spawn services execute requests; coordinator controls timing and actor participation.

## Acceptance criteria

On wave completion, place living participating heroes in timed rest before the next encounter. Use a short inter-wave duration and a longer inter-level duration, owned by this coordinator and configurable separately. Rest is the actual pacing interval, not an additional delay before another spawn timer. Activate the next encounter only after rest and any blocking dialogue permit it. Cancel rest transitions on defeat/reset/mode stop. Coordinate with tasks 07, 08 and 12; test cancellation, long level rest, full-resource heroes and pending dialogue.

Defeat during any delay cannot spawn old work; one active encounter; failed transitions cannot spawn; pacing has one owner.

## Verification and boundaries

Reset before spawn, defeat between waves, duplicate callbacks and repeated start/stop. Confirm desired delay values rather than silently changing combined current pacing.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

