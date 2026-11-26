# 04 — Extract leveling calculations and transaction

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 02, 03.

## Scope

Move level/stat/attribute calculations out of Actor/Hero/Enemy into a service returning calculated attributes and base stats.

## Implementation notes

Reuse LevelUtils formulas initially. Spawn passes enemy scaling inputs rather than Enemy querying LevelManager. Validate/calculate paid hero requests before committing charge and application. Apply the approved restoration formula through `LevelUpRestoration` for each resource while preserving modifiers.

## Acceptance criteria

Actor contains no leveling formulas/campaign lookup; failed requests spend nothing; modifiers survive; successful leveling restores resources with approved floor/cap.

## Verification and boundaries

Formula parity, insufficient funds, invalid/dead actor requests, resource floors/caps and level-up during status. Do not redesign difficulty curves.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

