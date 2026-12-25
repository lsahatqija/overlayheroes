# Item and affix reference

The [runtime item catalog](../../Assets/Resources/Items/Item%20Catalog.asset) contains 20 ordinary item types: 10 equipment items and 10 world items. The tables list all affixes each type can roll, using the stat names shown in the Unity affix assets.

## Rarity and rolls

| Rarity | Positive affixes | Negative affixes |
| --- | ---: | ---: |
| Common | 1 | 0 |
| Uncommon | 1 | 0 |
| Rare | 2 | 0 or 1 |
| Epic | 2 or 3 | 1 only with 3 positives |
| Legendary | 3 | 0 or 1 |

Rare, Epic, and Legendary each have a 50% chance to roll a drawback. Positive affixes are distinct within a roll. Eligible affixes have equal weight within each pool. At the same item level, a given drawback has the same strength across rarities. Each ordinary item draws from its own shared icon pool at every rarity.

## Shared drawback pool

A drawback lowers one of these stats: Arcane Resistance, Attack Damage, Attack Speed, Critical Chance, Dodge Chance, Healing Efficiency, Holy Resistance, Maximum Health, Maximum Stamina, Physical Resistance, Poison Resistance, or Stamina Regeneration.

The **Excluded drawbacks** column lists the stats to remove from that shared pool for each item. **None** means all 12 drawbacks are eligible.

## Equipment

| Item | Possible positive affixes | Excluded drawbacks |
| --- | --- | --- |
| Boots | Dexterity, Dodge Chance, Action Speed Multiplier, Stamina Regeneration, Endurance | Dodge Chance, Stamina Regeneration |
| Breastplate | Physical Resistance, Bleed Resistance, Maximum Health, Constitution, Vitality | Physical Resistance, Maximum Health |
| Gloves | Dexterity, Attack Speed, Critical Chance, Strength, Stamina Regeneration | Attack Speed, Critical Chance, Stamina Regeneration |
| Helm | Physical Resistance, Curse Resistance, Willpower, Constitution, Freeze Resistance | Physical Resistance |
| Potion | Health Regeneration, Stamina Regeneration, Healing Efficiency, Alchemy Efficiency, Poison Resistance | Stamina Regeneration, Healing Efficiency, Poison Resistance |
| Ring | Luck, Discovery, Critical Chance, Arcane Resistance, Holy Resistance | Critical Chance, Arcane Resistance, Holy Resistance |
| Scroll | Arcane Power, Holy Power, Curse Resistance, Healing Efficiency, Faith | Healing Efficiency |
| Sword | Attack Damage, Attack Speed, Critical Chance, Critical Damage, Strength | Attack Damage, Attack Speed, Critical Chance |
| Talisman | Faith, Holy Power, Holy Resistance, Curse Resistance, Willpower | Holy Resistance |
| Tome | Intelligence, Arcane Power, Arcane Resistance, Willpower, Alchemy Efficiency | Arcane Resistance |

## World items

| Item | Possible positive affixes | Excluded drawbacks |
| --- | --- | --- |
| Candle | Faith, Holy Power, Curse Resistance, Willpower | None |
| Coin | Luck, Discovery, Faith | None |
| Foraged Reagent (herbs and fungi) | Alchemy Efficiency, Poison Resistance, Health Regeneration, Healing Efficiency | Poison Resistance, Healing Efficiency |
| Gemstone | Arcane Power, Arcane Resistance, Holy Power, Holy Resistance | Arcane Resistance, Holy Resistance |
| Key | Discovery, Dexterity, Luck | None |
| Lantern | Discovery, Dodge Chance, Curse Resistance | Dodge Chance |
| Map | Discovery, Endurance, Maximum Stamina, Stamina Regeneration | Maximum Stamina, Stamina Regeneration |
| Monster Trophy | Physical Resistance, Bleed Resistance, Poison Resistance, Endurance | Physical Resistance, Poison Resistance |
| Relic Fragment | Faith, Holy Resistance, Arcane Resistance, Curse Resistance | Holy Resistance, Arcane Resistance |
| Tool | Dexterity, Strength, Alchemy Efficiency, Discovery | None |

## Test items

The runtime catalog retains Crypt Relic and Guard Charm as test items excluded from ordinary drops. The Salvage definition exists as a separate asset outside the runtime catalog.

| Item | Positive rolls | Negative rolls |
| --- | --- | --- |
| Crypt Relic | One roll from Test Strong (Strength) and Test Sturdy (Maximum Health) at Common through Legendary | One Test Heavy (reduced Attack Speed) at Rare through Legendary |
| Guard Charm | One Test Sturdy (Maximum Health) at Common through Legendary | One Test Heavy (reduced Attack Speed) at Common through Legendary |
| Salvage | One Test Sturdy (Maximum Health) at Unique | One Test Heavy (reduced Attack Speed) at Unique |
