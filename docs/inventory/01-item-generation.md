# Item definitions and generation

## Scope

Extend the existing Core item catalog and Unity item authoring assets. Define the rolled item record consumed by inventory, rewards, and UI.

## Acceptance criteria

- Author item types with candidate icons and eligible effects. Support Common, Uncommon, Rare, Epic, Legendary, and Unique with separate generation eligibility for ordinary loot and guaranteed Unique event rewards.
- Each generated instance has stable identity, a type, an icon reference, level, rarity, Essence sale value based on level and rarity, and its rolled effects or resolved values. Existing items retain their rolls if balance data changes under the agreed save contract.
- Generate level and effect variations for Unique event rewards. Support configurable scaling and eligibility rules for items with multiple attribute or stat modifiers and conditional effects. Validate missing icons, empty pools, invalid weights, and unsupported effect combinations.

## Testing requirements

- EditMode tests with controlled random input for eligible pools, rarity and level boundaries, multi-effect rolls, sale values, and invalid data. Verify ordinary generation excludes Unique and designated event generation produces it.
- Validate the authoring flow in Unity using fixture item types and placeholder tuning. Production item content and exact values belong to the follow-up branch.

See the [inventory plan](plan.md) for dependencies and open design decisions.
