# Combat drops and wave rewards

## Scope

Capture defeated enemy identity, effective level, and credited hero's effective Discovery and Luck at the existing death boundary. Buffer combat rolls by encounter. Queue non-combat Unique rewards at the campaign level until the next wave victory.

## Drop policy and save behavior

Each defeated enemy gets one ordinary drop roll with the same base weighting. The defeated enemy supplies the effective item level. Use the directly credited hero's effective Discovery and Luck when available. Otherwise use the last hero who dealt damage to that enemy. Player click damage leaves that credit intact. If the previous hero is no longer active, use their last recorded effective stats.

The runtime content catalog exposes drop and rarity tuning. Each kill's item drop chance is the base chance (10% by default) plus effective Discovery times the Discovery multiplier, capped at 100%. Uncredited kills use 0.1% Discovery and zero Luck by default. Set a boss wave's **Boss Unique Template Id** to a template that supports Unique generation. The boss reward uses the highest effective enemy level in that wave. Non-combat event producers call `GameManager.TryQueueUniqueReward` with a stable ID for the occurrence, the template ID, and the reward level. Include the NG cycle in repeatable event IDs when it distinguishes occurrences.

The victory checkpoint includes unresolved combat rewards and any queued non-combat rewards moved into the reward window. Reloading an interrupted victory reopens that window with its remaining items and a fresh countdown. A claim or sale saves the pending list and its inventory or Essence changes together. The Salvage template and its designation in Undead Crypts level 3 are test fixtures.

After three consecutive victorious waves without a combat item drop, the third wave awards one guaranteed ordinary item using the last kill's level and credited Luck. A normal drop or a boss Unique resets the streak. Defeat, abort, and skipped waves leave the streak alone. The streak is saved with the victory checkpoint.

## Acceptance criteria

- Each eligible defeat rolls under the agreed drop policy, including the final enemy. Discovery controls drop chance and Luck controls rarity. Read both values at the agreed point in kill processing, including equipment and tarot contributions.
- Pending loot stays outside inventory until the chosen victory reward commit. Old callbacks and repeated reward actions cannot regrant loot or leak it into another encounter.
- Exclude Unique from ordinary drops. Winning a designated boss wave guarantees its generated Unique reward. Designated non-combat events such as achievements earn a generated Unique immediately and add it to the durable campaign reward queue. Each distinct occurrence can earn another Unique, including in later NG cycles. Deduplicate delivery of the same occurrence.
- After a successful wave, show combat loot and any queued non-combat Uniques in the same modal. If the combined list is empty, proceed directly to rest and any scheduled dialogue. Pause gameplay using the same behavior as dialogue. Claim grants remaining items to inventory. Per-item Sell and Sell All convert the selected pending rewards to their Essence values without moving them through inventory.
- Right-clicking an unclaimed item opens the shared inspector in read-only mode. Keep sale actions on the reward window. Treat opening the inspector as deliberate input in the reward window for auto-claim cancellation.
- Auto-claim after 10 seconds using a timer that advances while gameplay is paused. Show the countdown and colored progress fill on Claim. Deliberate input directed at the reward window cancels timed auto-claim for that window. Keep manual actions available after cancellation. On quit with the modal open, auto-claim the remaining items even if timed auto-claim was canceled.
- Hide or disable the existing Skip action while the modal is open. Claiming the remaining items, selling the last individually listed item, or using Sell All closes the modal and advances to rest and any scheduled dialogue. Sold rewards cannot also be claimed, and duplicate actions cannot double-credit inventory or Essence.
- Discard pending combat drops on defeat or abort before victory. A mutual wipe in the same combat resolution counts as defeat and grants no combat loot or boss Unique. Keep non-combat Uniques queued through defeat, abort, and reload until they can be presented after a victory. Preserve existing kill-based Essence awards.
- Coordinate reward commit and checkpoint ordering with task 06.

## Testing requirements

- EditMode tests for input capture, no-drop outcomes, independent Discovery and Luck roll behavior, ordinary rarity caps, guaranteed Unique event awards, and idempotent encounter commit.
- PlayMode checks for final kill, boss, zero-drop and multi-drop waves, manual claim, auto-claim while paused, cancellation on deliberate window input, pointer movement leaving auto-claim active, quit after timer cancellation or partial sale, no-loot transition to rest and dialogue, countdown and fill, read-only inspection of unclaimed loot and its effect on the countdown, Skip being unavailable, single sales, selling the last item, Sell All, and selling then claiming the remaining items.
- Verify defeat or abort discards combat loot, a mutual wipe also withholds the boss Unique, and queued non-combat Uniques survive those outcomes and reload. Verify a later victory shows the queued items even when the wave rolled no combat loot.

## Verification status

- Nine focused EditMode tests passed for generation, combat drop tuning, and fixture assets. Ten reward and rest PlayMode checks passed for final-kill delivery, boss and non-combat Uniques, duplicate actions, countdown and inspection, sales, quit, defeat or abort, and checkpoint recovery.
- The non-combat Unique queue and occurrence keys are covered through a fixture caller. Connecting production events such as achievements belongs to the content branch.
- Remaining direct coverage includes combat drops already buffered before an abort, the combined effect of equipment and tarot on a reward roll, and a real-time countdown and quit/reload pass in a standalone build. The PlayMode countdown tests advance the game clock explicitly, and the quit test invokes the quit handler.
- The broader PlayMode run reported five recruitment-related failures. Review the recruitment fixtures in [step 07](07-hero-recruitment.md) and the campaign save/load case in [step 06](06-persistence-and-verification.md).

See the [inventory plan](plan.md) for dependencies and open design decisions.
