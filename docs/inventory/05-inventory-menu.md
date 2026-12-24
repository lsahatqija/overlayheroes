# Inventory menu and interactions

## Scope

Build the UI Toolkit menu using the existing slot sprites and inventory commands. Keep the hero panels outside the scrolling grid.

## Acceptance criteria

- Automatically pack items into 12 columns and at least three rows. Use the empty slot sprite for vacant cells and the rarity-specific slot sprite for each item. Extra rows scroll vertically while hero portraits and two equipment slots per hero stay visible.
- Support dragging an item from grid to hero slot and dragging equipped items back to the grid. Dropping onto an occupied hero slot opens **Replace Equipped Item?**. On confirmation, return the displaced item to the inventory. Invalid drops and cancellation preserve state and clean up the drag preview. Reflect deferred changes while the previous item remains equipped.
- Right-click offers Sell, Unequip for equipped items, and Equip to Hero 1–4, with Equip to Hero disabled for any hero without a free slot. Selling an equipped item clears its hero slot. Show the approved item details.
- Refresh the view when inventory, equipment, or roster changes. Route all mutations through the same commands and integrate with overlay picking.

## Testing requirements

- PlayMode or manual checks at 0, 36, and 37 inventory items, including scrolling while the hero panels remain visible.
- Exercise drag, cancel, replacement confirmation and cancellation, disabled equip actions, equipped sales, combat equipment changes, missing heroes, and resize. Verify pointer behavior in the Windows overlay build.

See the [inventory plan](plan.md) for dependencies and open design decisions.
