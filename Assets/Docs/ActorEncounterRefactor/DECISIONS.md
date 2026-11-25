# Decisions and open contracts

## Approved responsibilities

Actor owns live combat state and ability execution. A leveling service accepts requests and returns final calculated attributes/base stats; economy validates/commits paid upgrades. Presentation reads actor state and applies sprites/animation. Behaviour owns execution timing; animation never triggers gameplay or determines actor availability.

GameManager coordinates session/mode lifecycle. One runtime GameMode composes behaviour through services. Services protect their own data and invariants. GameManager does not mediate every attack or query. Mode teardown must finish before replacement starts.

## Approved gameplay

- Level-up restores 30% of maximum health/stamina, floors each at 50% of maximum and caps at maximum. Working interpretation: clamp(previousCurrent + 0.30*newMaximum, 0.50*newMaximum, newMaximum). New maximum/previous absolute resource interpretation was proposed, not separately confirmed.
- Cancelled casts refund half their paid cost and receive one second remaining cooldown. Apply once, clamp refund to maximum. Working interpretation: one second from cancellation, even if original remainder was shorter.
- Regeneration continues normally during attacks, at half speed while recovering and double speed while resting. Applies to both resources with modifiers/caps.
- Targets lock at cast acceptance. Invalid targets at execution miss and cancel; never retarget automatically.
- Dialogue blocks combat and advances automatically after a constant delay stored in Constants. Numerical value is not yet specified. Preserve manual advance/skip unless separately changed.
- Empty waves are filtered before runtime spawning/selection. Prepare a runtime view rather than rewriting authored assets.
- Persistence implementation is deferred. Leave existing save helpers as they are.

## Open decisions and implementation gates

1. Multi-target invalidation: user has not accepted the recommendation that valid locked targets resolve and cancellation/refund occurs only when none remain valid. Confirm whether any invalid target cancels the entire cast. Whole-cast cancellation requires validating all targets before applying effects. Do not silently choose or partially apply then refund.
2. If all ordinary waves are empty or final/boss wave is empty, skipping the entire level/boss is not authorized. Reject unusable content with diagnostics pending a fallback policy.
3. Encounter delay values: choose desired pacing explicitly when removing the extra spawn delay; the currently configured delay and actual combined delay differ.
4. Checkpoint retention, NG+ curves and future cross-mode state transfer are deferred; retain existing rules.

## Proposed technical contracts

These make the approved direction coherent but are not additional confirmed product rules: dead/retired actors cannot be leveled back to life; a valid-target dodge alone does not cancel; combat blocking freezes cast/cooldown/status/regeneration clocks with no catch-up; dialogue advancement uses an independent advancing clock and lives in the coordinator; resting/recovery are mutually exclusive states; notifications describe committed state and membership; UI failures cannot interrupt authoritative death processing.

## Evidence and safety

Source areas: Assets/Scripts/Actor.cs, Heroes, Enemies, Abilities, EventBus, Managers, Core, Menus and Content. Descriptive architecture/UML is in repository docs; historical strategy and safety rules are in ../Architecture. Preserve useful existing pure combat/progression/modifier models rather than rewriting them.

This pack is planning only. No implementation tests/builds were run to author it. Status/evidence belongs in PLAN.md. Existing historical completion markers are not evidence that these new tasks have passed.

