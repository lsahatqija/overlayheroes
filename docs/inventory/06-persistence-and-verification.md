# Persistence and end-to-end verification

## Scope

Persist inventory and equipment in the campaign save. Coordinate the persistence boundary early with ownership and wave rewards.

## Acceptance criteria

- Persist the Favorite flag on each item. Save rolled item records, including their Essence value and location, against the campaign save. Delete the campaign?s item state when the save is deleted or replaced by a new campaign. Preserve equipment by stable authored hero identity across deaths and departures and re-equip it when that hero returns. Restore compatible older saves, rebuild equipment effects once, and follow the agreed handling for missing content or heroes.
- Persist the non-combat Unique reward queue as soon as an eligible event earns a reward. Preserve it across defeat, abort, and reload until victory can present the rewards. Persist reward resolution so a previously claimed or sold item cannot be presented again. Honor the chosen cooldown lifetime. On quit with the reward modal open, claim and save the remaining items once, including after the countdown was canceled or some items were sold. Coordinate item reward commits and campaign checkpoints so interruption cannot replay or silently lose a committed award under the supported save flow.
- Verify the normal loop from combat through reward, inventory, equipment effects, unequip, sale, and the next wave.

## Testing requirements

- EditMode save tests for old saves, round trips, absent heroes with saved gear, missing references, and repeated loads. Verify Favorites persist across reload and remain protected by inventory Sell All. Verify queued non-combat Uniques survive reload and resolve once after a later victory.
- PlayMode or standalone checks for victory through reward and reload, quit and reload with the modal open after countdown cancellation or a partial sale, duplicate claim or sale attempts, death with a queued equipment change, defeat/retry, departing and returning heroes, Essence sales, and growing the inventory beyond 36 items.

See the [inventory plan](plan.md) for dependencies and open design decisions.
