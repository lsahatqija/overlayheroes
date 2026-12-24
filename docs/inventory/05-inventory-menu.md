# Inventory menu and interactions

## Scope

Build the UI Toolkit inventory menu and item inspect window using the existing slot sprites and inventory commands. Keep the hero panels outside the scrolling grid.

## Acceptance criteria

- Automatically pack items into 12 columns and at least four rows. Use the empty slot sprite for vacant cells and the rarity-specific slot sprite for each item. Extra rows scroll vertically while hero portraits and two equipment slots per hero stay visible.
- Open the inventory from the existing HUD button in a Tarot-style drawer. Put a separate horizontal section for each living hero above the grid, with the portrait followed by two item slots. Sort the grid by rarity, level, or Essence value in either direction. Break ties by acquisition order.
- Support dragging an item from grid to hero slot and dragging equipped items back to the grid. Dropping onto an occupied hero slot opens **Replace Equipped Item?**. On confirmation, return the displaced item to the inventory. Invalid drops and cancellation preserve state and clean up the drag preview. Reflect deferred changes while the previous item remains equipped.
- Right-clicking an item in the inventory grid or a hero equipment slot opens the item inspect window for that instance. Show the rolled item name colored by rarity, the icon over the matching rarity slot sprite, and the item type, rarity, level, and Essence sale value.
- List every rolled effect with its resolved value. Show positive and negative effects with their direction, plus activation type and cooldowns where applicable. Display the selected instance's rolled properties so two items from the same template can show different values. Authoring and displaying specific trigger conditions belongs to the item content work.
- The inspect window offers Sell, Unequip for equipped items, and an equip action for each living hero labeled by class, such as **Equip to Knight**. List heroes in current party order, frontmost first, and disable the action for any hero without a free slot. Confirm individual sales of Favorites. Other sales proceed immediately. Selling an equipped item follows the existing unequip and deferred sale rules. Refresh the actions if the item moves and close the window if the item is sold.
- Let the player mark or unmark Favorites on owned items through the inspect window. Show a small star in the top-right corner of the item slot while a Favorite is in the grid or equipped.
- Move the Settings **Sell Loot** action to the inventory menu and label it **Sell All**. Connect it to the favorite-aware inventory bulk-sale command.
- Use the same inspector for right-click on an unclaimed reward. Show the rolled properties and effects in read-only mode there.
- Refresh the view when inventory, equipment, or roster changes. Route all mutations through the same commands and integrate with overlay picking.
- Cap campaign ownership at 96 items, including equipped gear, on new grants and claims. Claim rewards up to the available space and leave excess rewards pending. The inventory must open while the reward window is visible so players can sell gear to free space. Pre-content saves require no capacity migration.
- Default **Auto-Sell** to on and persist the player's choice. When a claim would exceed capacity, sell only as many eligible items as needed, lowest Essence value first. Protect Favorites, equipped items, and items reserved by deferred changes. Include the sales and proceeds in the reward checkpoint.

## Testing requirements

- PlayMode or manual checks for four default rows, a fifth row at 49 items, and scrolling while the hero panels remain visible.
- Right-click an inventory item and an equipped item. Check rarity name color and slot art for all six ranks. Verify the window shows instance-specific stats, positive and negative effects, activation type and cooldowns, and the correct actions before and after equipping or selling.
- Verify toggling Favorite updates the star in both grid and equipment slots, inventory Sell All preserves Favorites, and the old Settings action is removed. Verify the reward inspector shows the same properties with no item actions.
- Exercise drag, cancel, replacement confirmation and cancellation, disabled equip actions, equipped sales, combat equipment changes, missing heroes, and resize. Verify pointer behavior in the Windows overlay build.
- At 96 items, verify that a claim stays pending with Auto-Sell off. With Auto-Sell on, verify that it sells the cheapest eligible item, preserves protected items, and records the sale and claim together.

See the [inventory plan](plan.md) for dependencies and open design decisions.
