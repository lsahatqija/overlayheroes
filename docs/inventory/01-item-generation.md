# Item definitions and generation

## Scope

Extend the existing Core item catalog and Unity item authoring assets. Define the template contract for the [base item authoring editor](08-base-item-authoring-editor.md) and the rolled item record consumed by inventory, rewards, and UI.

## Acceptance criteria

- Generate from the authored icon pool and the selected tier's independent positive and negative effect pools and integer counts. Each pool entry sets a roll weight and references a reusable affix asset that supplies the prefix or suffix and base values. Use the template's scaling and the rarity rank modifier to resolve effect values. Use base cost to calculate Essence sale value.
- Support Common, Uncommon, Rare, Epic, Legendary, and Unique with separate generation eligibility for ordinary loot and guaranteed Unique event rewards.
- Each generated instance has stable identity, a type, an icon reference, level, rarity, Essence sale value based on level and rarity, and its rolled effects or resolved values. Existing items retain their rolls if balance data changes under the agreed save contract.
- Generate level and effect variations for Unique event rewards. Support configurable scaling and eligibility rules for items with multiple attribute or stat modifiers and conditional effects. Validate missing icons, empty pools, invalid weights, and unsupported effect combinations.

## Roll rules

Each tier specifies an exact count for each pool. Every draw uses the full weighted pool, so a single entry can satisfy several draws. Rolls with the same effect ID share one effect entry and one naming slot. Every affix can supply a prefix or suffix regardless of its pool. The display order is `[1st prefix] [Item Name] of [3rd prefix] [2nd suffix] and [4th suffix]`. Omit unused fragments and their connecting words. Additive modifiers sum and multipliers compound. Repeated entries share their activation, cooldown, and charges.

Each rolled modifier uses `authored value × template scaling × rarity rank modifier × (1 + item level / 1000)`. For example, a level 50 Epic item with template scaling of 1.05 and a rank modifier of 1.1 applies a factor of 1.21275 to each authored value before stacking. Essence sale value uses `base cost × (1 + item level / 1000) × tier sale multiplier`, rounded to the nearest integer with halves rounded up. Ordinary callers supply a level and an eligible Common through Legendary tier. Designated event callers supply a level and a type with a Unique tier.

## Testing requirements

- EditMode tests with controlled random input for eligible pools, rarity and level boundaries, tier-specific positive and negative rolls, authored counts, scaling, icon selection, sale values, and invalid data. Verify ordinary generation excludes Unique and designated event generation produces it.
- Validate the authoring flow in Unity using fixture item types and placeholder tuning. Production item content and exact values belong to the follow-up branch.

See the [inventory plan](plan.md) for dependencies and open design decisions.
