# 08 — State-driven actor presentation

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 05, 06, 07.

## Scope

Extract sprites, Animator references and visual timers to a presentation component observing actor state.

## Implementation notes

Remove damage activation and actor availability decisions from animation. Give death highest visual priority; transient level-up/attack visuals cannot overwrite newer state. Migrate serialized references safely.

- Intro uses the LevelUp sprite for 1.5 seconds of scaled game time after initialization. Actor logic owns the window and prevents targeting and cast admission during it.
- Ascending also uses the LevelUp sprite and interrupts Attack and Recovery. Death takes priority over every visual.
- A cast that exhausts stamina keeps its Attack visual through the attack window. Show Recovery afterward if the actor is still exhausted.
- Recovery and Resting each have an optional sprite slot, fall back to Idle until their artwork is authored, and use the existing idle breathing motion.
- Recovery pulses green more slowly than the red hit flash. The flash samples the authored RGB keys and tangents from `Damaged-Red.anim` in code. Red takes precedence on a hit during recovery, and green resumes if recovery is still active. The tint preserves opacity and plays alongside transform motion. Resting uses the normal tint except when hit.
- Each ability selects Attack, Ability, or Ultimate in its Inspector. The slot selects the matching actor sprite and Animator state. Unassigned alternate sprites reuse Attack. The shared controller starts with the current attack clip in all three slots and supports an independently authored clip per state. Content validation checks that actor controllers expose the three state names on the Base Layer.

## Acceptance criteria

Provide distinct Recovery and Resting presentation states with optional authored sprites. Presentation follows entry into and exit from party rest; it cannot control the rest duration or regeneration. Preserve existing serialized sprite data. Verify intro expiry, Attack into Recovery, damage during Recovery, rest-to-fight, and rest-to-death.

Gameplay works with no presentation component; playback speed, missing clips and skipped frames do not change combat results.

## Verification and boundaries

Headless behaviour plus PlayMode sprite checks and 1920x1080/1280x720 reference comparisons. Record prefab/GUID migration and rollback.

## Migration notes

The Animator and sprite references moved to `ActorPresentation` on 37 actor prefabs. Prefab GUIDs, existing component IDs, and referenced asset GUIDs are preserved. The original `Damaged-Red.anim` remains available as a reference. Roll back the affected prefabs, controller, runtime, validator, and tests together to restore the legacy playback path.

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

