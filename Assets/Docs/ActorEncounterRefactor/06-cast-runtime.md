# 06 — Owned casts and locked targeting

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 02, 05.

## Scope

Introduce accepted/pending/executed/cancelled cast state owned by actor execution. Gameplay time, not animator timing, controls windup/effect/recovery.

## Implementation notes

Capture locked targets and actual paid cost on acceptance. Adapt composed and subclass abilities to one execution/cancellation contract. Revalidate locked targets without retargeting. Resolve against surviving valid targets and cancel only if none remain.

## Acceptance criteria

Each cast completes once. Invalid targets miss. For living actors, cancellation refunds half the actual cost once and sets remaining cooldown to one second. Retirement freezes resources and ends all cast and cooldown work. Healing/damage notifications report actual applied outcomes.

## Verification and boundaries

Target death/removal, owner death, partial and total multi-target invalidation, zero cost, refund cap, repeated cancellation, cooldown below/above one second and actual healing.

## Implementation

- The actor owns the pending cast, its locked targets, actual stamina spend, and gameplay-time deadlines. Windup starts at 0.15 seconds at 1× attack speed and scales with attack speed. Recovery and normal cooldown retain their previous attack-speed-scaled formulas. Cast time pauses during active dialogue.
- Composed and subclass abilities make target choices once at acceptance. Execution checks that each locked actor is active, alive, targetable, and still in its roster. Position and preferred-target order are selection criteria. Ascending immunity still blocks delivery to an Ascending target, and an Ascending caster's pending cast keeps its original deadline.
- A partial cast resolves against the surviving targets with no refund. Losing all locked targets clears recovery, refunds half the actual stamina spend up to maximum stamina, and replaces the ability's remaining cooldown with one second. Retirement drops the pending cast and cooldowns while leaving resources frozen.
- Damage and healing notifications use actual resource changes. Invalid targets that are still present can display a miss.

## Verification on Unity 6000.3.26f1

- PlayMode passed 12 tests, including legacy cancellation without retargeting, partial composed resolution, actual healing, owner retirement, and Ascending during a pending cast. The two authored-scene baseline failures reproduced and four opt-in tests were skipped.
- EditMode passed 28 of 29, including the updated ability-scaling characterization and stamina refund bounds. The baseline authored-content validation failure reproduced.
- The Windows x64 scripts-only build against the existing player succeeded. The isolated records in `%TEMP%/oh-step05` are `Casting-Final-PlayMode.xml`, `Casting-Verified-EditMode.xml`, and `Casting-Final-Build.log`.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

