# Item definitions and generation

## Scope

Extend the existing Core item catalog and Unity item authoring assets. Define the template contract for the [base item authoring editor](08-base-item-authoring-editor.md) and the rolled item record consumed by inventory, rewards, and UI.

## Acceptance criteria

- Generate from the authored icon pool and the selected tier's independent positive and negative effect pools and integer counts. Each chosen effect carries its prefix or suffix and tier-specific base values. Use the template's level scaling and base cost when resolving effect values and item value.
- Support Common, Uncommon, Rare, Epic, Legendary, and Unique with separate generation eligibility for ordinary loot and guaranteed Unique event rewards.
- Each generated instance has stable identity, a type, an icon reference, level, rarity, Essence sale value based on level and rarity, and its rolled effects or resolved values. Existing items retain their rolls if balance data changes under the agreed save contract.
- Generate level and effect variations for Unique event rewards. Support configurable scaling and eligibility rules for items with multiple attribute or stat modifiers and conditional effects. Validate missing icons, empty pools, invalid weights, and unsupported effect combinations.

## Roll rules

Each tier specifies an exact count for each pool. Every draw uses the full weighted pool, so a single entry can satisfy several draws. Rolls with the same effect ID share one effect entry and one prefix or suffix. Keep effects in first-roll order within their prefix or suffix group when displaying the item name. Additive modifiers sum and multipliers compound. Repeated entries share their activation, cooldown, and charges.

Level 1 uses the authored effect values. Each additional level adds the template's level scaling factor to the scale applied to additive values and to the distance of a multiplier from 1. Multipliers have a floor of zero. Essence sale value is base cost times that same level scale times the tier's sale multiplier, rounded to the nearest integer with halves rounded up. Ordinary callers supply a level and an eligible Common through Legendary tier. Designated event callers supply a level and a type with a Unique tier.

## Testing requirements

- EditMode tests with controlled random input for eligible pools, rarity and level boundaries, tier-specific positive and negative rolls, authored counts, scaling, icon selection, sale values, and invalid data. Verify ordinary generation excludes Unique and designated event generation produces it.
- Validate the authoring flow in Unity using fixture item types and placeholder tuning. Production item content and exact values belong to the follow-up branch.

See the [inventory plan](plan.md) for dependencies and open design decisions.
