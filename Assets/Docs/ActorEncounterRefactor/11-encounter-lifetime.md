# 11 — Encounter scheduling and cancellation

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 05, 10.

## Scope

One coordinator owns preparing/spawning/active/completed/cancelled encounter states and all pending transitions.

## Implementation notes

Remove independent EnemyManager five-second scheduling. Invalidate pending work on defeat/reset/mode stop. Spawn services execute requests; coordinator controls timing and actor participation.

## Acceptance criteria

On wave completion, place living participating heroes in timed rest before the next encounter. Use a short inter-wave duration and a longer inter-level duration, owned by this coordinator and configurable separately. Rest is the actual pacing interval, not an additional delay before another spawn timer. Activate the next encounter only after rest and any blocking dialogue permit it. Cancel rest transitions on defeat/reset/mode stop. Coordinate with tasks 07, 08 and 12; test cancellation, long level rest, full-resource heroes and pending dialogue.

Defeat during any delay cannot spawn old work; one active encounter; failed transitions cannot spawn; pacing has one owner.

## Implementation

GameManager owns preparation, spawning, active combat, completion, and cancellation. EnemyManager reports whether it committed a ready roster. The opening delay is five seconds, ordinary and pre-boss rest lasts seven seconds, and inter-level and inter-zone rest lasts ten seconds. Blocking dialogue pauses the active countdown.

A wave with no ready enemies logs a warning using the authored level asset as its Unity Console context. The warning also identifies the authored wave. The failed wave is excluded for the current run, and campaign traversal continues without victory events or boss completion credit. Resetting the checkpoint lets the next run try those wave definitions again.

## Verification and boundaries

Reset before spawn, defeat between waves, duplicate callbacks, repeated start and stop, and zero-enemy ordinary or boss spawns.

## Verification on Unity 6000.3.26f1

- Compilation succeeded. Authored content validation reported zero errors and two duplicate zone-order warnings.
- PlayMode passed 25 of 26 tests. The new regressions passed, including ordinary and boss skips, 5/7/10-second countdowns, reset, defeat, and stop. The existing dialogue and full-resource rest regression passed. The known Init Args initialization error reproduced during the hero-retargeting test.
- EditMode passed 68 of 75 tests. The same seven legacy combat characterization failures reproduced.
- The full Windows x64 player build succeeded at `Builds/Phase11/OverlayHeroes.exe` with zero build errors or warnings.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

