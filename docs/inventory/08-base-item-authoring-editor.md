# Base item authoring editor

## Scope

Build a Unity editor for creating and editing basic item templates. Extend the existing ItemBaseAsset, ItemAffixAsset, and ItemCatalogAsset where practical so the data edited in Unity is the data used by procedural generation. Use fixture assets to verify this branch. Production item content and tuned values belong to the follow-up branch.

## Acceptance criteria

- Authors can create a template with a stable identity, a name, a base item cost, a level scaling value, and a pool of candidate item sprites.
- Each of the six rarity tiers has its own positive effect pool and negative effect pool. Provide independent integer counts for positive and negative effects for each tier, including zero.
- Each pool entry references an affix asset and sets its relative roll weight for that item and rarity. The affix supplies the prefix or suffix, modifier values, and effect parameters. Reuse an affix across templates and rarity pools. The rarity's rank modifier scales the shared base values.
- The generator uses the selected rarity's pools, counts, and effect values, applies the template's level scaling to the values for the rolled item level, and chooses an icon from the template pool. It uses the authored base cost as an input to the agreed item value calculation.
- Report invalid data in the editor, including missing effect references or icons, negative counts or cost, and a count that the selected pool cannot satisfy under the approved roll rules. A zero-count pool may be empty.
- Saved templates load back into the editor with their tier assignments and values intact. Define how existing single-sprite and flat-modifier assets are preserved when extending the schema.

## Testing requirements

- In Unity, create and reopen a fixture template with two icons, distinct Common and Rare effect pools, both prefix and suffix entries, and different positive and negative counts. Include a tier with zero negative effects and one with an invalid count.
- With controlled random input, verify a generated item only uses the selected rarity's pools and that a shared affix can resolve to different magnitudes in two tiers. Verify a level change exercises the scaling input, the icon comes from the selected template, and changes to base cost feed the rolled item value.
- Verify an edited template affects subsequent generation while previously rolled inventory items retain their stored values.

See the [inventory plan](plan.md) for dependencies and open design decisions.
