# Persistence and end-to-end verification

## Scope

Persist inventory and equipment in the campaign save. Coordinate the persistence boundary early with ownership and wave rewards.

## Acceptance criteria

- Persist the Favorite flag on each item. Save rolled item records, including their Essence value and location, against the campaign save. Delete the campaign's item state when the save is deleted or replaced by a new campaign. Preserve equipment by stable authored hero identity across deaths and departures and re-equip it when that hero returns. Restore compatible older saves and rebuild equipment effects once.
- Persist the non-combat Unique reward queue as soon as an eligible event earns a reward. Preserve it across defeat, abort, and reload until victory can present the rewards. Persist reward resolution so a previously claimed or sold item cannot be presented again. Honor the chosen cooldown lifetime. On quit with the reward modal open, claim and save the remaining items once, including after the countdown was canceled or some items were sold. Coordinate item reward commits and campaign checkpoints so interruption cannot replay or silently lose a committed award under the supported save flow.
- Verify the normal loop from combat through reward, inventory, equipment effects, unequip, sale, and the next wave.

## Save behavior

- Inventory, queued rewards, campaign progression, and Essence share one checkpoint. Committed inventory commands write their projected ownership and Essence before applying the change in memory. A deferred equipment change saves once the effect releases it. A death cancels any queued change involving that hero.
- Older checkpoints with no inventory or reward data load with empty item state. Stored rolls preserve their values, Favorite status, and assignment even if the current catalog lacks their template, icon, or affix. Equipment uses the modifiers in the saved roll and skips unsupported entries. A missing hero prefab is skipped if the rest of the party can load. If no saved hero can be restored, the checkpoint remains available when the content returns.
- An absent hero's gear stays assigned to their authored identity. A full wipe keeps the last saved party available for a retry. Item effect cooldowns and charges live with the item for the loaded campaign session, including through unequip and re-equip. Loading a campaign starts fresh effect state.
- On quit, claim the remaining rewards that fit under the inventory capacity and Auto-Sell rules. Rewards that cannot fit stay pending in the checkpoint.

## Testing requirements

- EditMode save tests for old saves, round trips, absent heroes with saved gear, missing references, and repeated loads. Verify Favorites persist across reload and remain protected by inventory Sell All. Verify queued non-combat Uniques survive reload and resolve once after a later victory.
- PlayMode or standalone checks for victory through reward and reload, quit and reload with the modal open after countdown cancellation or a partial sale, duplicate claim or sale attempts, death with a queued equipment change, defeat/retry, departing and returning heroes, Essence sales, and growing the inventory beyond 36 items.

## Verification status

- All 110 EditMode and 78 PlayMode tests passed in Unity 6000.3.26f1. PlayMode covers the claimed gear loop through the next wave, cooldown reset, missing and returning heroes, reward recovery, and inventory capacity.
- The quit-and-reload tests invoke Unity's quit callback in PlayMode. Standalone process exit was outside this verification run.

See the [inventory plan](plan.md) for dependencies and open design decisions.
