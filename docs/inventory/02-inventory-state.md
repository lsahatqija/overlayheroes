# Inventory, equipment, and selling

## Scope

Provide shared commands for UI and reward callers. Keep one authoritative owner and location for each item instance. Integrate selling with the existing economy.

## Acceptance criteria

- Grant places items in shared inventory. Equip and unequip move items between inventory and hero slots, enforcing single ownership and two slots per hero.
- Support equipment changes during combat. A confirmed replacement moves the displaced item into inventory. Keep gear assigned to its saved hero across departures and re-equip it on return. Direct swaps between equipped items are out of scope. Rejected actions preserve inventory, equipment, and balances.
- Sell removes the item and grants its assigned Essence value exactly once. Selling an equipped item also unequips it as part of the same operation. Repeated or stale commands cannot duplicate an item or payout.
- Track deferred removals and replacements while an active effect is running. Resolve deferred changes once the blocking effect ends, whether it completes or is canceled. For a deferred sale, credit Essence when the item comes off. If the hero dies first, cancel the queued change and pending sale, retain the saved gear, and leave the balance unchanged.
- Store Favorite as mutable state on the owned item instance. Preserve it as the item moves between inventory and equipment. The inventory Sell All command sells eligible unequipped items from the grid and excludes Favorites at the command boundary. Individual sales remain available for Favorites.
- Expose current inventory and equipment snapshots and change notifications so drag and context actions can share command behavior.

## Testing requirements

- EditMode tests for grant, equip, third-item attempt, unequip, replacement, transfer, duplicate requests, and selling both equipped and unequipped items.
- Verify bulk sale with a mix of Favorites, other inventory items, and equipped items. Check repeated commands, Essence totals, and that unmarking a Favorite restores bulk-sale eligibility.
- Verify passive removal and deferred active-effect replacement, including repeated commands while a replacement is queued. Verify deferred sales credit Essence once on removal after effect completion or cancellation, and death cancels a queued equip, unequip, replacement, or sale.
- Verify hero departure, return, and party reorder preserve ownership and restore the correct equipment.

See the [inventory plan](plan.md) for dependencies and open design decisions.
