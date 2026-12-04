# 09 — Prepare valid runtime wave content

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 01.

## Scope

Filter empty waves from a runtime view of the active catalog before selection, without modifying authored assets.

## Implementation notes

Validate referenced zones, levels, waves, enemy components, slots and capacity. Warn about and exclude empty or malformed waves. Keep ordinary-only and boss-only levels, and exclude levels with neither usable phase. Return explicit content failure when no playable campaign remains.

## Acceptance criteria

No empty wave is selected; no silent empty encounter deadlock. Invalid content is reported before enabling gameplay.

## Implementation

Game startup prepares the active catalog before initializing recruitment or entering the menu. The first usable ordinary wave opens the level when present. Later ordinary selections use the prepared pool. The authored ordinary-wave count controls pacing, then the campaign advances to the boss if present or completes the level. Invalid references, enemy prefabs, and slot overflows produce warnings and the affected wave or level is excluded.

The editor validator shares the catalog checks. The runtime startup check also uses the active spawn-slot binding and configured enemy party limit. The changes are confined to code and tests and can be reverted together without an asset migration.

## Verification and boundaries

Mixed pools, null entries, all-empty levels, ordinary-only and boss-only levels, missing components and overflow.

## Verification on Unity 6000.3.26f1

- Compilation succeeded. The authored content validator reported zero errors and two duplicate zone-order warnings.
- Direct Play Mode startup in `SampleScene` reached the menu with all four enemy spawn slots bound.
- PlayMode passed 20 of 21 tests, including both scene smoke tests and the new regressions for runtime selection, authored-pool preservation, and invalid content. The recruitment readiness test failed because Init Args reported missing manager dependencies.
- EditMode passed 67 of 74 tests, including authored content validation. Seven legacy combat characterization tests failed on actor bindings or combat assertions.
- The Windows x64 player build succeeded at `Builds/Phase09/OverlayHeroes.exe`.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

