# 05 — Atomic death and retirement

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 02, 03.

## Scope

Separate combat lifetime from corpse presentation lifetime. Make death/dismiss/reset idempotent and reason-aware.

## Implementation notes

Disable participation, cancel owned combat work, synchronize state and remove membership before completed notifications. Dispose status modifiers and actor-owned cloned ScriptableObjects. Keep visual corpse expiry independent.

## Acceptance criteria

No posthumous attacks, duplicate kill rewards or repeated wipe facts; corpses remain visible without combat membership.

## Implementation

- Lethal damage closes combat participation immediately. It cancels pending casts and cooldowns, freezes resources, clears statuses on the dead actor, and releases its runtime ability instances. Statuses on surviving actors continue ticking after their caster dies.
- Death removes the actor from the combat roster before publishing defeat or wipe events. The death sprite takes priority and the existing five-second presentation timer handles corpse removal.
- Dismissal and enemy reset use the same combat cleanup and remove discarded actors immediately without defeat or wipe events.

## Verification and boundaries

Death during windup, repeated damage, dismissal/reset, status expiry and destruction. Never grant kill rewards for dismissal/reset.

### Unity 6000.3.26f1

- PlayMode passed nine tests, including `RetirementCancelsWindupAndPreservesPoisonOnSurvivors`. The two authored-scene smoke failures reproduced and four opt-in tests were skipped.
- EditMode passed 27 of 28. The content validator reported the same missing bindings as Step 04.5 in the isolated project.
- The Windows x64 build succeeded.
- The isolated results are in `%TEMP%/oh-step05` as `Verified-PlayMode.xml`, `Verified-EditMode.xml`, `Verified-Build.log`, and `Player/OverlayHeroes.exe`.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

