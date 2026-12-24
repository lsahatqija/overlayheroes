# Item definitions and generation

## Scope

Extend the existing Core item catalog and Unity item authoring assets. Define the template contract for the [base item authoring editor](08-base-item-authoring-editor.md) and the rolled item record consumed by inventory, rewards, and UI.

## Acceptance criteria

- Generate from the authored icon pool and the selected tier's independent positive and negative effect pools and integer counts. Each chosen effect carries its prefix or suffix and tier-specific base values. Use the template's level scaling and base cost when resolving effect values and item value.
- Support Common, Uncommon, Rare, Epic, Legendary, and Unique with separate generation eligibility for ordinary loot and guaranteed Unique event rewards.
- Each generated instance has stable identity, a type, an icon reference, level, rarity, Essence sale value based on level and rarity, and its rolled effects or resolved values. Existing items retain their rolls if balance data changes under the agreed save contract.
- Generate level and effect variations for Unique event rewards. Support configurable scaling and eligibility rules for items with multiple attribute or stat modifiers and conditional effects. Validate missing icons, empty pools, invalid weights, and unsupported effect combinations.

## Testing requirements

- EditMode tests with controlled random input for eligible pools, rarity and level boundaries, tier-specific positive and negative rolls, authored counts, scaling, icon selection, sale values, and invalid data. Verify ordinary generation excludes Unique and designated event generation produces it.
- Validate the authoring flow in Unity using fixture item types and placeholder tuning. Production item content and exact values belong to the follow-up branch.

See the [inventory plan](plan.md) for dependencies and open design decisions.
