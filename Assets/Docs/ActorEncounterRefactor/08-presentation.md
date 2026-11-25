# 08 — State-driven actor presentation

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 05, 06, 07.

## Scope

Extract sprites, Animator references and visual timers to a presentation component observing actor state.

## Implementation notes

Remove damage activation and actor availability decisions from animation. Give death highest visual priority; transient level-up/attack visuals cannot overwrite newer state. Migrate serialized references safely.

## Acceptance criteria

Provide a distinct resting animation state and authored sprite. Presentation follows entry into and exit from party rest; it cannot control the rest duration or regeneration. Migrate the new sprite reference without losing existing serialized sprite data. Verify rest-to-fight and rest-to-death visuals; death takes priority.

Gameplay works with no presentation component; playback speed, missing clips and skipped frames do not change combat results.

## Verification and boundaries

Headless behaviour plus PlayMode sprite checks and 1920x1080/1280x720 reference comparisons. Record prefab/GUID migration and rollback.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

