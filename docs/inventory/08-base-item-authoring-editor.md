# Base item authoring editor

## Scope

Build a Unity editor for creating and editing basic item templates. Extend the existing ItemBaseAsset, ItemAffixAsset, and ItemCatalogAsset where practical so the data edited in Unity is the data used by procedural generation. Use fixture assets to verify this branch. Production item content and tuned values belong to the follow-up branch.

## Acceptance criteria

- Authors can create a template with a stable identity, a name, a base item cost, a level scaling value, and a pool of candidate item sprites.
- Each of the six rarity tiers has its own positive effect pool and negative effect pool. Provide independent integer counts for positive and negative effects for each tier, including zero.
- Each pool entry references an affix asset and sets its relative roll weight for that item and rarity. The affix supplies the prefix or suffix, modifier values, and effect parameters. Reuse an affix across templates and rarity pools. The rarity's rank modifier scales the shared base values.
- The generator uses the selected rarity's pools, counts, and effect values, applies the template's level scaling to the values for the rolled item level, and chooses an icon from the template pool. It uses the authored base cost as an input to the agreed item value calculation.
- Report invalid data in the editor, including missing effect references or icons, negative counts or cost, and a count that the selected pool cannot satisfy under the approved roll rules. A zero-count pool may be empty.
- Saved templates load back into the editor with their tier assignments and values intact. Every template uses an icon pool and at least one enabled rarity. All generated modifiers come from affixes.

## Testing requirements

- In Unity, create and reopen a fixture template with two icons, distinct Common and Rare effect pools, both prefix and suffix entries, and different positive and negative counts. Include a tier with zero negative effects and one with an invalid count.
- With controlled random input, verify a generated item only uses the selected rarity's pools and that a shared affix can resolve to different magnitudes in two tiers. Verify a level change exercises the scaling input, the icon comes from the selected template, and changes to base cost feed the rolled item value.
- Verify an edited template affects subsequent generation while previously rolled inventory items retain their stored values.

## Authoring in Unity

1. Use **Assets > Create > Items > Affix Definition** to create reusable prefix or suffix assets. Set the affix ID, name, modifiers, and activation parameters.
2. Use **Assets > Create > Items > Base Definition** to create a template. Give the item and its icons stable IDs. Enable the rarities this template can roll, then set the rank and sale multipliers and the two weighted pools for each enabled tier. Disabled tiers retain their settings. Every draw uses the full pool, so one entry can satisfy multiple rolls.
3. Add the template to **Base Items** on the item catalog used by the runtime content catalog. The template's pools reference affixes directly. Inspect the catalog for duplicate item IDs and errors on referenced content.

Keep stable item and icon IDs for assets referenced by saves. Generation reads the tier pools, and existing rolls keep their saved effect values and sale value.

The sample catalog in [ItemFixtures](../../Assets/Tests/EditMode/ItemFixtures) demonstrates a Common and Rare template with two icons and shared affix settings.

## Playable test loot

The runtime item catalog contains **Guard Charm**, which raises maximum health and reduces attack speed, and **Crypt Relic**, which rolls Strength or maximum health and can reduce attack speed at Rare and above. Both can drop from Common through Legendary. The designated boss in Undead Crypts level 3 awards the Unique **Salvage** fixture.

Defeat enemies and win the wave to open the reward window. Right-click a reward to inspect the roll, claim it, and open Inventory to test equipping, Favorites, and sales. To fill the grid quickly in a local test session, temporarily raise **Discovery Multiplier** on the Runtime Content Catalog, then restore it after testing.

See the [inventory plan](plan.md) for dependencies and open design decisions.
