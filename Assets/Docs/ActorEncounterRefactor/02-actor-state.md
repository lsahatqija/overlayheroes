# 02 — Authoritative actor state

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 01.

## Scope

Make CombatantState authoritative for live resources, effective stats and combat participation. Keep calculated base data separate from read-only observations.

## Implementation notes

Restrict mutable public fields, audit UI/ability/status consumers and stop treating mirrored health/alive values as independent inputs. Update base stats in place rather than replacing CombatantState or ModifierSet.

## Acceptance criteria

Modifiers survive base-stat changes; external callers cannot silently overwrite live state; all ability paths read the same effective stats.

## Verification and boundaries

Test active modifiers through stat updates and parity of legacy/composed ability damage.

## Implementation

Actors publish resource changes after updating `CombatantState`, and actor HUDs read resource percentages from that state. Calculated stats are applied explicitly and numeric stat and attribute snapshots are detached from their sources. Base-stat updates retain the state and its modifier handles. Living actors still receive the full refill used by the existing level-up path until Step 04 applies `LevelUpRestoration`. A base-stat update preserves an actor's death state.

Legacy and composed abilities both read effective combat stats at effect resolution. Their existing cast scheduling, targeting, and authored damage formulas are preserved. Death callbacks are entered through the resolver's lethal result so they no longer depend on an alive mirror.

## Verification on Unity 6000.3.26f1

- EditMode passed 27 of 28 tests, including the two Step 02 regressions. The existing content test reported the same 42 errors as the baseline.
- The two bootstrap PlayMode failures reproduced, with the four opt-in regressions skipped by default. Running the paid level-up regression explicitly was inconclusive at recruitment, matching the baseline. The same bootstrap failure prevented a visual HUD check.
- Unity compiled the runtime and test assemblies. The Windows x64 build reported success and repeated the known missing script binding messages. The executable is at `%TEMP%/overlayheroes-verified-d246075fa58c49e495cac728292582ec/Player-Step02/OverlayHeroes.exe`, with the build report in `Step02-Build.log` in that project's root.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

