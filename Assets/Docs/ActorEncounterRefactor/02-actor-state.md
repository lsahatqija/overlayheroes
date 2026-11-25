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

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

