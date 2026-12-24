# Equipped effects

## Scope

Integrate equipment with Actor and CombatantState. Reuse disposable combat modifier handles where applicable and derive stat changes from effective attributes through the existing progression path.

## Acceptance criteria

- Equipment affects only its wearer. Item modifiers use the existing combat modifier ordering and stacking policies. Evaluate effective attributes before progression derives combat stats, rounding attribute values to whole points. Leveling and other modifiers preserve equipment contributions without compounding them.
- Unequipping, replacing, selling equipped gear, and hero teardown remove the corresponding modifiers and event subscriptions.
- Equipment changes during combat update the wearer. Equipment and tarot can contribute to effective Discovery and Luck for loot rolls. Passive modifiers can be removed immediately from passive-only gear. During an active effect, queue unequip until that effect ends. Install replacement effects after the previous item is unequipped.
- Provide framework hooks and a test fixture for a timed active effect. Signal when an effect ceases to be active, whether it completes or is canceled, so queued equipment changes can resolve. On death, cancel queued equipment changes before teardown can complete them. Production item effects belong to the follow-up branch.

## Testing requirements

- EditMode tests for mixed attribute and direct-stat modifiers, two items, base-stat rebuilds, and removal order.
- PlayMode combat checks for immediate passive removal, queued unequip during an active effect, completion, replacement effect ordering, death canceling queued changes before teardown, and cleanup on detach or retirement. Verify combat equipment changes and that equipment and tarot bonuses reach the effective loot inputs.

See the [inventory plan](plan.md) for dependencies and open design decisions.
