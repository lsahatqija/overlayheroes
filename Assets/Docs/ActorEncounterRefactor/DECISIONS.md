# Decisions and open contracts

## Approved responsibilities

Actor owns live combat state and ability execution. A leveling service accepts requests and returns final calculated attributes/base stats; economy validates/commits paid upgrades. Presentation reads actor state and applies sprites/animation. Behaviour owns execution timing; animation never triggers gameplay or determines actor availability.

GameManager coordinates session/mode lifecycle. One runtime GameMode composes behaviour through services. Services protect their own data and invariants. GameManager does not mediate every attack or query. Mode teardown must finish before replacement starts.

## Approved gameplay

- For health and stamina independently, level-up applies `clamp(previousCurrent + 0.30 * newMaximum, 0.50 * newMaximum, newMaximum)`. `previousCurrent` is the absolute resource amount before leveling. Keep the formula in `LevelUpRestoration` so tuning it does not require changing its callers.
- A hero-requested upgrade costs Essence and grants one level. Game logic can grant multiple levels for free, applying restoration once using the final maxima. A living hero must be initialized, in the party, and outside encounter rest to receive a level. Other combat states allow leveling. Heroes and enemies can initialize above level 1. Enemy scaling retains its existing formulas until the enemy progression model is designed.
- Cancelled casts refund half their paid cost and receive one second remaining cooldown. Apply once, clamp refund to maximum. Working interpretation: one second from cancellation, even if original remainder was shorter.
- Retirement freezes resources and cancels the actor's pending casts without a refund. Applied statuses belong to their affected actors and continue after the caster retires. The death sprite overrides other sprite requests.
- Successful level-ups enter or restart [Ascending](05.5-ascending.md).
- Regeneration continues normally during attacks, at half speed while recovering and double speed while resting. Applies to both resources with modifiers/caps.
- Targets lock at cast acceptance. At execution, skip invalid targets and affect surviving valid targets. Cancel the cast if no valid targets remain. Never retarget automatically.
- Dialogue blocks combat and advances automatically after a constant delay stored in Constants. Numerical value is not yet specified. Preserve manual advance/skip unless separately changed.
- Empty waves are filtered before runtime spawning/selection. Prepare a runtime view rather than rewriting authored assets.
- When an enemy fails initialization, roll back the staged wave while retries remain. After finite retries, proceed with enemies that initialized successfully.
- Keep the effective encounter pacing at five seconds before the opening wave, seven seconds between waves or before a boss, and ten seconds between levels or zones.
- If a validated wave produces no ready enemies, warn with its authored level asset and drop that wave from the current run. Advance without victory events or credit for a defeated boss.
- Persistence implementation is deferred. Leave existing save helpers as they are.

## Open decisions and implementation gates

1. If all ordinary waves are empty or final/boss wave is empty, skipping the entire level/boss is not authorized. Reject unusable content with diagnostics pending a fallback policy.
2. Unusable authored levels or boss waves fail content validation before startup. Runtime spawn failures follow the approved skip rule above.
3. Checkpoint retention, NG+ curves and future cross-mode state transfer are deferred; retain existing rules.

## Proposed technical contracts

### Rest-period clarification

Resting is a coordinated downtime state for the living hero party between encounters, distinct from stamina-exhaustion recovery. On wave completion, the encounter coordinator places participating heroes into rest for a short duration. Between levels the rest duration is longer and may contain optional dialogue between heroes. Rest has its own animation state and sprite, selected by presentation from actor state, and applies the approved 2x health/stamina regeneration. Heroes do not cast during rest. Reaching full resources does not end rest early; the coordinator owns its duration and transition into the next encounter.

Hero conversation content and selection rules remain open. Optional dialogue support does not imply a required conversation after every level. Defeat, reset, and mode stop cancel pending rest transitions. Rest is the pacing interval before the next spawn.

Confirmed: rest dialogue pauses gameplay exactly like boss dialogue. Pause attacks, cast timers, cooldowns, status timers, regeneration and the rest countdown. Dialogue auto-advance continues on its independent clock. On completion or skip, resume the remaining rest duration without gameplay catch-up; dialogue therefore extends wall-clock downtime. The next encounter cannot activate while dialogue is active. Presentation may continue displaying the resting sprite; this is not a request to freeze the dialogue UI or its timer.

These make the approved direction coherent but are not additional confirmed product rules: dead/retired actors cannot be leveled back to life; a valid-target dodge alone does not cancel; combat blocking freezes cast/cooldown/status/regeneration clocks with no catch-up; dialogue advancement uses an independent advancing clock and lives in the coordinator; resting/recovery are mutually exclusive states; notifications describe committed state and membership; UI failures cannot interrupt authoritative death processing.

## Evidence and safety

Source areas: Assets/Scripts/Actor.cs, Heroes, Enemies, Abilities, EventBus, Managers, Core, Menus and Content. Descriptive architecture/UML is in repository docs; historical strategy and safety rules are in ../Architecture. Preserve useful existing pure combat/progression/modifier models rather than rewriting them.

This pack is planning only. No implementation tests/builds were run to author it. Status/evidence belongs in PLAN.md. Existing historical completion markers are not evidence that these new tasks have passed.

