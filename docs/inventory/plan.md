# Inventory system plan

Build a shared inventory for procedurally generated combat loot. Each item can be equipped by one hero at a time, each hero has two slots, and only equipped items affect gameplay. Loot is generated from defeated enemies during combat and awarded during the reward phase after a successful wave.

This branch delivers the inventory framework, including configurable generation, effects, and rewards. Exact item types, effects, and balance values belong in a separate branch. Use clearly identified fixtures to verify the framework.

## Tasks

| Task | Depends on |
| --- | --- |
| [01 Item definitions and generation](01-item-generation.md) | Define the template contract alongside 08 |
| [08 Base item authoring editor](08-base-item-authoring-editor.md) | Template contract from 01. Verify the editor and generator together |
| [02 Inventory, equipment, and selling](02-inventory-state.md) | Item instance contract from 01, ownership and economy decisions |
| [03 Equipped effects](03-equipped-effects.md) | Contracts from 01 and 02, effect rules |
| [04 Combat drops and wave rewards](04-wave-rewards.md) | 01 and 02, reward and drop rules. Integrate effective Discovery and Luck from 03 |
| [05 Inventory menu and interactions](05-inventory-menu.md) | Read and command contracts from 02, UI and interaction rules |
| [07 Hero identity and recruitment](07-hero-recruitment.md) | Define the identity contract alongside 02 and 06 |
| [06 Persistence and end-to-end verification](06-persistence-and-verification.md) | Persistence contract agreed alongside 02, integration with 03–05 |

## Implementation status

- **04 Combat drops and wave rewards** — Implemented and exercised with fixtures. The combat drop and claim/sell flow, read-only inspection, and checkpoint recovery passed focused Unity tests. Production non-combat reward events belong to the content branch. Verification gaps are tracked in [step 04](04-wave-rewards.md#verification-status).
- **06 Persistence and end-to-end verification** — Inventory commands, equipment assignments, Essence, and queued rewards persist through the campaign checkpoint. Unity tests cover campaign reload, reward resolution, roster changes, and the next wave. See [step 06](06-persistence-and-verification.md) for the save behavior.

## Existing integration points

- `Assets/Scripts/Core/LoadoutSystem.cs`, `Assets/Scripts/Items`, and `LoadoutAuthoring` provide item bases, affixes, effect definitions, and runtime modifier primitives.
- `EnemyManager.EnemyDied` has both the defeated enemy and the credited damage. `EconomyManager` already uses effective Discovery for Essence. The existing campaign reward phase has a timer and a skip path, and its wave reward quality is a separate concept from item rarity.
- `ToolkitView` is the existing menu foundation. `Assets/Classic_RPG_GUI/Items/Item_Slots` contains an empty slot sprite and one for each of the six rarities.
- The campaign already captures and saves progression at victory. Item ownership and the reward commit must agree with that checkpoint if items persist.

## Decisions to resolve

The table records confirmed rules and the decisions still open.

| Topic | Confirmed rules and remaining decisions |
| --- | --- |
| Ownership and lifetime | Inventory belongs to a campaign save. Equipment stays saved to its hero and is re-equipped when that hero returns. A returning hero is the same authored hero recruited again. Only one live roster entry per authored hero type is allowed. Heroes remain eligible to return throughout the campaign. Gear stays assigned across departures and deaths. Deleting the save or replacing it by starting a new campaign deletes its items. |
| Hero and slot identity | Two interchangeable slots per hero. Use stable authored hero identity across departures and returns. Players cannot rearrange the party directly. Recruitment, dismissal, and defeat can change positions. List equip actions by class in current party order, frontmost first. |
| Grid behavior | Pack items automatically into nine columns and at least three rows. Use the slot sprite for each item's rarity. Sort by rarity, level, or Essence value, with acquisition order for ties. Scroll horizontally within the grid if the overlay is too narrow. |
| Full equipment and transfers | Dropping onto an occupied slot opens **Replace Equipped Item?**. Confirming returns the displaced item to inventory. **Equip to Hero** is disabled for heroes without a free slot. Direct swaps between equipped items are out of scope. |
| When changes are allowed | Players can change equipment during combat. Passive-only gear can be removed immediately. Queue removal during an active effect until it ends. A replacement takes effect only after the original item is unequipped. |
| Favorites and bulk selling | Mark or unmark owned items as Favorites. Save the flag with the item and show a small star in the upper-right corner of its slot. Move **Sell Loot** from Settings to Inventory under **Sell All**. Bulk selling skips Favorites. The plan scopes inventory Sell All to unequipped items in the grid. |
| Capacity and Auto-Sell | Campaign ownership is capped at 96 items, including equipped gear. Rewards that cannot fit stay pending. **Auto-Sell** defaults to on and sells the lowest-value eligible inventory items to make room. It protects Favorites, equipped items, and items reserved by deferred changes. Players can open the inventory from the reward window and sell gear manually. |
| Selling | Each item has an Essence value based on level and rarity. Selling grants Essence and unequips the item if equipped. Credit Essence when a sold item comes off the hero if unequip is deferred. Confirm individual sales of Favorites. Other sales proceed immediately. Tune the price curve in the follow-up branch. |
| Drop rules | Each defeated enemy can roll one ordinary item, with the same base weighting across enemies and the effective enemy level as the item level. Direct hero credit takes priority, with fallback to the last hero who dealt damage. Player clicks leave that credit intact. Effective Discovery controls drop chance and effective Luck controls rarity, including equipment and tarot contributions. Uncredited kills use configurable defaults of 0.1% Discovery and zero Luck. Ordinary drops range from Common through Legendary. |
| Reward delivery | Pause gameplay like dialogue and show earned items with per-item **Sell**, plus **Claim** and **Sell All**. Claim adds remaining items to inventory. Auto-claim after 10 seconds unless deliberate input in the reward window cancels it. Show the countdown and colored progress fill on Claim. Skip the modal when there are no earned items and proceed to rest and any dialogue. Claim remaining items on quit. Hide or disable Skip while the modal is open. Claiming or selling the last reward advances to rest and any scheduled dialogue. Discard pending combat drops, including boss Uniques, on defeat or abort before victory. A mutual wipe counts as defeat. Keep non-combat Uniques in a durable earned queue through losses and present them in this modal after the next wave victory. |
| Generation and balance | Unique items are guaranteed by designated events such as boss defeats and achievements. Generate their level and effect variations. An eligible event can grant another Unique each time it occurs, including in later NG cycles. Deduplicate delivery of the same event occurrence. Defer the exact eligible events, Unique rolls, item pools, scaling, and affix rules to the content branch. |
| Item template authoring | Templates have an icon pool, a base cost, a level scaling value, and separate positive and negative affix pools per rarity. Pool entries reference reusable affix assets, and the rarity rank modifier scales their values. Counts are exact and independent. Repeated effects stack into one entry with one name fragment. See [roll rules](01-item-generation.md#roll-rules) for ordering, level scaling, and sale values. |
| Effect rules | Support passive modifiers and effects with a tracked active lifetime. Use test fixtures to exercise both. Exact item effects, including emergency healing behavior, belong to the follow-up branch. Cancel queued equipment changes if the hero dies, including pending sales that require unequip. Resolve queued changes once the blocking effect ends, whether it completes or is canceled. On hero death, cancel the queued change before effect teardown. |
| Menu details | The existing Inventory button opens a Tarot-style drawer. Each living hero has a separate horizontal section above the grid with their portrait followed by two equipment slots. Right-click an item to inspect its rarity-colored name and slot, rolled properties and effects, and item actions. Use **Close** or Escape to dismiss the inventory inspector. Right-click an unclaimed reward to open the same inspector in read-only mode. |

## Definition of done

The player can protect an item from inventory bulk selling by marking it as a Favorite. A designer can author a base template in Unity and use it to generate items. A credited kill can generate a rolled item, a successful wave awards it once, and the player can right-click it to inspect its rolled properties and can equip, unequip, and sell it through the inventory menu. Equipment follows the agreed slot and ownership rules, and its effects update only the equipped hero. Verify loss, mutual wipe, Skip being unavailable during the reward modal, timeout, durable non-combat rewards, party changes, overflow, and campaign save and reload.
