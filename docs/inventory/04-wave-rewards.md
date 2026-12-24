# Combat drops and wave rewards

## Scope

Capture defeated enemy identity, effective level, and credited hero's effective Discovery and Luck at the existing death boundary. Buffer rolls by encounter and connect delivery to the campaign reward lifecycle.

## Acceptance criteria

- Each eligible defeat rolls under the agreed drop policy, including the final enemy. Discovery controls drop chance and Luck controls rarity. Read both values at the agreed point in kill processing, including equipment and tarot contributions.
- Pending loot stays outside inventory until the chosen victory reward commit. Old callbacks and repeated reward actions cannot regrant loot or leak it into another encounter.
- Exclude Unique from ordinary drops. Designated boss defeats, achievements, and other approved events guarantee a generated Unique item. Each distinct occurrence can grant another Unique, including in later NG cycles. Guard against repeated delivery of the same occurrence.
- Open a modal list of earned items after a successful wave with loot. If no items were earned, skip the modal and proceed to rest and any scheduled dialogue. Present Unique rewards in the same modal, including rewards earned outside combat. Pause gameplay using the same behavior as dialogue. Claim grants remaining items to inventory. Per-item Sell and Sell All convert the selected pending rewards to their Essence values without moving them through inventory.
- Auto-claim after 10 seconds using a timer that advances while gameplay is paused. Show the countdown and colored progress fill on Claim. Deliberate input directed at the reward window cancels timed auto-claim for that window. Keep manual actions available after cancellation. On quit with the modal open, auto-claim the remaining items even if timed auto-claim was canceled.
- Ensure sold rewards cannot be claimed and duplicate actions cannot double-credit inventory or Essence. Resolve existing reward skip behavior and pending loot on failure or reset according to the agreed rules. Preserve existing kill-based Essence awards.
- Coordinate reward commit and checkpoint ordering with task 06.

## Testing requirements

- EditMode tests for input capture, no-drop outcomes, independent Discovery and Luck roll behavior, ordinary rarity caps, guaranteed Unique event awards, and idempotent encounter commit.
- PlayMode checks for final kill, boss, zero-drop and multi-drop waves, manual claim, auto-claim while paused, cancellation on deliberate window input, pointer movement leaving auto-claim active, quit after timer cancellation or partial sale, no-loot transition to rest and dialogue, Unique rewards from outside combat, countdown and fill, single sales, Sell All, selling then claiming the remaining items, failure or restart, and simultaneous wipe resolution.

See the [inventory plan](plan.md) for dependencies and open design decisions.
