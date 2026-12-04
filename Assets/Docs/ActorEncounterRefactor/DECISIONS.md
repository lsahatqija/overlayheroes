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
- Full dialogue blocks combat and advances every six seconds per line. Preserve manual advance and skip. Quips leave gameplay running. Off suppresses all dialogue, Quips enables hero-canvas playback, and Full enables both formats.
- Dialogue may be always available, once per save, once per NG cycle, or subject to a cooldown measured in completed waves. A hero's death quip can fire on entry to the death state.
- Empty waves are filtered before runtime spawning/selection. Prepare a runtime view rather than rewriting authored assets.
- When an enemy fails initialization, roll back the staged wave while retries remain. After finite retries, proceed with enemies that initialized successfully.
- Keep the effective encounter pacing at five seconds before the opening wave, seven seconds between waves or before a boss, and ten seconds between levels or zones.
- If a validated wave produces no ready enemies, warn with its authored level asset and drop that wave from the current run. Advance without victory events or credit for a defeated boss.
- Each mode owns its progress under a stable save key. A future central user save will track the associated mode saves. The campaign save includes progression, recruited heroes and Essence and loads only from the hero menu. See [the checkpoint behavior](14-game-mode.md#save-ownership).

## Content admission and campaign totals

1. A level with usable ordinary waves, a usable boss, or both participates in progression. The last usable phase clears the level. A level with neither is excluded before progression is constructed.
2. Emit asset-specific Console warnings for invalid waves and levels. Exclude them from the runtime campaign. Startup fails if no playable campaign remains. Runtime spawn failures follow the approved skip rule above.
3. Persist the NG+ cycle and cumulative waves, levels, and zones cleared in the campaign checkpoint. Older checkpoints retain their stored cycle and level total. Their previously untracked wave and zone counters start at zero.
4. NG+ curve tuning and cross-mode state transfer are deferred. Fresh recruitment replaces the campaign save, and Load Game resumes it explicitly.

## Proposed technical contracts

### Rest-period clarification

Resting is a coordinated downtime state for the living hero party between encounters, distinct from stamina-exhaustion recovery. Every completed wave enters Reward, then Rest. The wave determines reward availability and quality. Reward lasts five seconds when there is something to show and supports skip. Empty Reward completes after one second. The reward window is a future feature. The existing rest durations apply after Reward. Rest has its own animation state and applies 2x health and stamina regeneration. Heroes do not cast during rest, and reaching full resources does not end rest early.

Optional hero conversations can start two seconds into Rest when authored conditions match. Defeat, reset, and mode stop cancel pending rest transitions. Rest is the pacing interval before the next spawn.

Full rest dialogue pauses attacks, cast timers, cooldowns, status timers, regeneration, and the rest countdown. Dialogue auto-advance continues on its independent clock. Completion or skip resumes the remaining rest duration without catch-up, so full dialogue extends wall-clock downtime.

These make the approved direction coherent but are not additional confirmed product rules: dead/retired actors cannot be leveled back to life; a valid-target dodge alone does not cancel; combat blocking freezes cast/cooldown/status/regeneration clocks with no catch-up; dialogue advancement uses an independent advancing clock and lives in the coordinator; resting/recovery are mutually exclusive states; notifications describe committed state and membership; UI failures cannot interrupt authoritative death processing.

## Evidence and safety

Source areas: Assets/Scripts/Actor.cs, Heroes, Enemies, Abilities, EventBus, Managers, Core, Menus and Content. Descriptive architecture/UML is in repository docs; historical strategy and safety rules are in ../Architecture. Preserve useful existing pure combat/progression/modifier models rather than rewriting them.

This pack is planning only. No implementation tests/builds were run to author it. Status/evidence belongs in PLAN.md. Existing historical completion markers are not evidence that these new tasks have passed.

