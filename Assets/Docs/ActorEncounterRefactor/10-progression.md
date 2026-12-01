# 10 — Transactional encounter progression

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 09.

## Scope

Retain pure CampaignProgression, but guard completion with active encounter identity and immutable before/after snapshots.

## Implementation notes

Reject duplicate/stale completion and ensure rejected state transitions cannot continue mutating progression. Capture completed and next encounters without exposing mutable historical state.

## Acceptance criteria

Exactly one advancement per encounter; retained results remain unchanged. Existing progression/checkpoint rules preserved.

## Implementation

The wave countdown assigns a unique encounter ID. The enemy roster carries that ID after a successful spawn and includes it in its wipe notification. Completion requires the active ID and a successful transition to Victory. A reset or defeat invalidates pending and active IDs, including when a listener resets the game during the Victory transition.

Campaign progression returns immutable completed and next encounter positions. Checkpoint reset replaces the current position and preserves the existing campaign totals and zone. The runtime retains the authored wave counts, pacing, and notification order.

## Verification and boundaries

Ordinary/boss/level/zone/cycle boundaries, duplicate completion, checkpoint reset and result immutability. Save helpers remain untouched.

## Verification on Unity 6000.3.26f1

- Compilation succeeded. Authored content validation reported zero errors and two duplicate zone-order warnings.
- EditMode passed 68 of 75 tests, including every progression test. The same seven legacy combat characterization failures recorded in Step 09 reproduced.
- PlayMode passed 21 of 22 tests, including both scene smoke tests, the rest-to-spawn regression, and the new encounter identity regression. The same Init Args failure in the recruitment readiness test reproduced.
- The incremental Windows x64 player build succeeded at `Builds/Phase10/OverlayHeroes.exe` with zero build errors or warnings.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

