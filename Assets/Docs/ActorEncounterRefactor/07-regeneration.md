# 07 — Explicit activity and regeneration

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 02, 06.

## Scope

Regenerate independently of attack/busy gating. Represent normal, recovering and resting activity explicitly.

## Implementation notes

Stamina regenerates at 0.5× during normal combat and attacks, 1× during exhaustion recovery, and 2× during encounter rest. Health regenerates at 1×, 0.5×, and 2× in those same activities. Both resources regenerate at 1× while Ascending. Effective modifiers and resource caps still apply. Dead or retired actors do not regenerate.

## Acceptance criteria

Resting is inter-encounter downtime for the hero party. Coordinator commands start and end rest, and it continues after stamina fills. Rest suppresses casting and doubles both regeneration rates. Stamina exhaustion recovery ends at full stamina. Dialogue pauses regeneration and the rest countdown, which resume without catch-up. Cover the transition from wave completion through rest into the next encounter, reaching full resources before rest ends, dialogue pause and resume, and retirement during rest.

Equal elapsed time yields the expected restoration regardless of attack cadence. Rest and recovery cannot accidentally stack.

## Verification and boundaries

Fixed-time tests per activity, modifiers, maximum clamps and combat blocking. Preserve exhaustion thresholds unless separately classified.

## Implementation

- Actors regenerate health and stamina independently of attack windup and cast recovery. A spend that exceeds available stamina starts exhaustion recovery. If stamina reaches its cap partway through an update, normal regeneration rates apply to the remaining time.
- The encounter coordinator enters hero-party rest on wave completion. Rest prevents new casts and cancels pending casts with the existing living-caster refund and cooldown rules. It ends when the next wave successfully spawns. Recruits join the current rest, while retirement and teardown stop participation.
- One dialogue-aware countdown replaces the stacked progression and enemy-spawn timers. The initial wave keeps its five-second lead-in. By default, rest lasts seven seconds between ordinary waves or before a boss, and ten seconds between levels or zones. These totals preserve the previous effective pacing. Defeat, reset, and disabling the coordinator clear its pending countdown.
- Dialogue freezes actor regeneration and the next-wave countdown without catch-up. An Ascending actor retains the approved 1× rate for the remainder of Ascending, including when encounter rest starts during that time. The rest sprite and animation are tracked in Step 08.

## Verification on Unity 6000.3.26f1

The results below predate the stamina rate change. The rate and recovery-boundary assertions have been updated for the new values.

- EditMode passed 67 tests, including authored content validation and fixed-time tests for all three activity rates, modifiers, caps, and retirement.
- The focused actor PlayMode suite passed 17 tests. It covered regeneration while busy, exhaustion recovery, wave completion through rest and spawn, reaching full resources during rest, dialogue pause and skip, and retirement during rest.
- The full Windows x64 build succeeded.
- Isolated records are in `%TEMP%/oh-step05` as `Regeneration-Final-EditMode.xml`, `Regeneration-Final-PlayMode.xml`, `Regeneration-Full-Build.log`, and `RegenerationPlayer/OverlayHeroes.exe`.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

