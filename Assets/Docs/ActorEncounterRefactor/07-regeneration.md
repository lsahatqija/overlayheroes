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

## Implementation

- Actors regenerate health and stamina independently of attack windup and recovery. Normal activity uses 1×, stamina exhaustion uses 0.5×, and encounter rest uses 2×. Effective modifiers and resource caps still apply. Exhaustion retains the existing rule that a spend exceeding available stamina starts recovery, and recovery ends at full stamina.
- The encounter coordinator enters hero-party rest on wave completion. Rest prevents new casts and cancels pending casts with the existing living-caster refund and cooldown rules. It ends when the next wave successfully spawns. Recruits join the current rest, while retirement and teardown stop participation.
- One dialogue-aware countdown replaces the stacked progression and enemy-spawn timers. The initial wave keeps its five-second lead-in. By default, rest lasts seven seconds between ordinary waves or before a boss, and ten seconds between levels or zones. These totals preserve the previous effective pacing. Defeat, reset, and disabling the coordinator clear its pending countdown.
- Dialogue freezes actor regeneration and the next-wave countdown without catch-up. An Ascending actor retains the approved 1× rate for the remainder of Ascending, including when encounter rest starts during that time. The rest sprite and animation are tracked in Step 08.

## Verification on Unity 6000.3.26f1

- EditMode passed 67 tests, including authored content validation and fixed-time tests for all three activity rates, modifiers, caps, and retirement.
- The focused actor PlayMode suite passed 17 tests. It covered regeneration while busy, exhaustion recovery, wave completion through rest and spawn, reaching full resources during rest, dialogue pause and skip, and retirement during rest.
- The full Windows x64 build succeeded.
- Isolated records are in `%TEMP%/oh-step05` as `Regeneration-Final-EditMode.xml`, `Regeneration-Final-PlayMode.xml`, `Regeneration-Full-Build.log`, and `RegenerationPlayer/OverlayHeroes.exe`.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

