# Item and affix reference

The [runtime item catalog](../../Assets/Resources/Items/Item%20Catalog.asset) contains 41 ordinary item types across equipment, world items, and enemy signature items. The tables list all affixes each type can roll, using the stat names shown in the Unity affix assets.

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

## Enemy signature items

Each signature item can drop only from its listed enemy on a Rare, Epic, or Legendary roll. The regular item pool is still eligible on those kills. Each signature item uses one character icon at all three rarities and follows the same affix rules as other items of that rarity. The enemies that headline boss encounters are reserved for Unique items.

### Undead Crypts

| Enemy | Item | Possible positive affixes | Excluded drawbacks |
| --- | --- | --- | --- |
| Acolyte | Acolyte's Binding | Arcane Power, Curse Resistance, Willpower, Intelligence | None |
| Skeleton Archer | Archer's Bone Arrowhead | Dexterity, Critical Chance, Critical Damage, Attack Damage | Critical Chance, Attack Damage |
| Skeleton Soldier | Crypt Warrior's Buckle | Physical Resistance, Constitution, Maximum Stamina, Endurance | Physical Resistance, Maximum Stamina |
| Ghoul | Ghoul's Claw | Attack Speed, Attack Damage, Critical Chance, Strength | Attack Speed, Attack Damage, Critical Chance |
| Wraith | Wraith's Shroud | Dodge Chance, Curse Resistance, Arcane Resistance, Freeze Resistance | Dodge Chance, Arcane Resistance |

### Cursed Swamp

| Enemy | Item | Possible positive affixes | Excluded drawbacks |
| --- | --- | --- | --- |
| Bog Zombie | Bogbound Fetish | Poison Resistance, Curse Resistance, Vitality, Maximum Health | Poison Resistance, Maximum Health |
| Drowner | Drowner's Grasp | Strength, Endurance, Maximum Stamina, Physical Resistance | Maximum Stamina, Physical Resistance |
| Fungal Fey | Feycap Pendant | Dodge Chance, Luck, Poison Resistance, Arcane Power | Dodge Chance, Poison Resistance |
| Swamp Hag | Hag's Crooked Staff Head | Arcane Power, Curse Resistance, Alchemy Efficiency, Willpower | None |
| Plague Rat | Ratbone Charm | Dodge Chance, Poison Resistance, Discovery, Action Speed Multiplier | Dodge Chance, Poison Resistance |
| Hollowcap Sentinel | Sentinel's Cap Fragment | Physical Resistance, Poison Resistance, Constitution, Maximum Health | Physical Resistance, Poison Resistance, Maximum Health |
| Fungal Mage | Sporecaster's Focus | Arcane Power, Intelligence, Poison Resistance, Alchemy Efficiency | Poison Resistance |
| Fungal Thrall | Thrall's Splintered Axe | Strength, Attack Damage, Critical Damage, Poison Resistance | Attack Damage, Poison Resistance |
| ZombieBara | ZombieBara's Crowncap | Maximum Health, Vitality, Poison Resistance, Health Regeneration | Maximum Health, Poison Resistance |

### Demonic Abyss

| Enemy | Item | Possible positive affixes | Excluded drawbacks |
| --- | --- | --- | --- |
| Sorcerer | Abyssal Sorcerer's Focus | Arcane Power, Intelligence, Willpower, Arcane Resistance | Arcane Resistance |
| Succubus | Enchanter's Mirror | Arcane Power, Willpower, Curse Resistance, Dodge Chance | Dodge Chance |
| Hellhound | Hellhound Fang | Attack Speed, Critical Chance, Critical Damage, Attack Damage | Attack Speed, Critical Chance, Attack Damage |
| Hellknight | Hellknight's Gauntlet | Strength, Attack Damage, Physical Resistance, Arcane Resistance | Attack Damage, Physical Resistance, Arcane Resistance |
| Imp | Imp's Lucky Horn | Luck, Dodge Chance, Discovery, Arcane Power | Dodge Chance |
| Jailer | Jailer's Shackle | Strength, Physical Resistance, Maximum Stamina, Endurance | Physical Resistance, Maximum Stamina |
| Incubus | Velvet Hidden Dagger | Dexterity, Critical Chance, Critical Damage, Attack Speed | Critical Chance, Attack Speed |

## Boss Uniques

Winning a boss wave guarantees its Unique reward at the highest defeated enemy level in that wave. Each item rolls three distinct bonuses with equal weights from the listed pool and always applies its listed drawback. The existing item-level scaling applies to all four modifiers.

| Zone | Boss | Item | Possible bonuses | Drawback |
| --- | --- | --- | --- | --- |
| Undead Crypts | Death Knight | Conqueror's Broken Blade | Attack Damage, Strength, Critical Damage, Bleed Resistance | Attack Speed |
| Undead Crypts | Necromancer | Necromancer's Grimoire | Arcane Power, Intelligence, Curse Resistance, Endurance | Holy Resistance |
| Undead Crypts | Bone Golem | Crypt Golem's Core | Physical Resistance, Maximum Health, Constitution, Bleed Resistance | Dodge Chance |
| Undead Crypts | Revenant King | Revenant King's Crown | Strength, Willpower, Curse Resistance, Maximum Stamina | Stamina Regeneration |
| Undead Crypts | The Lich | Lich's Phylactery | Intelligence, Arcane Power, Arcane Resistance, Freeze Resistance | Maximum Health |
| Cursed Swamp | Pestilent Croaker | Croaker's Venom Sac | Poison Resistance, Alchemy Efficiency, Dexterity, Attack Speed | Healing Efficiency |
| Cursed Swamp | Plague Nymph | Nymph's Tarnished Mirror | Dodge Chance, Arcane Resistance, Curse Resistance, Luck | Physical Resistance |
| Cursed Swamp | Swamp Witch | Witch's Brewing Flask | Alchemy Efficiency, Healing Efficiency, Health Regeneration, Poison Resistance | Attack Damage |
| Cursed Swamp | Fungal Horror | Horror's Fungal Heart | Health Regeneration, Vitality, Poison Resistance, Curse Resistance | Action Speed Multiplier |
| Cursed Swamp | Rotting Behemoth | Behemoth's Rotten Core | Maximum Health, Physical Resistance, Strength, Endurance | Attack Speed |
| Demonic Abyss | Matron | Matron's Broodstone | Vitality, Health Regeneration, Healing Efficiency, Arcane Resistance | Maximum Stamina |
| Demonic Abyss | Possessor | Mind's Eye | Willpower, Curse Resistance, Discovery, Critical Chance | Physical Resistance |
| Demonic Abyss | Wizard | Wizard's Unstable Wand | Arcane Power, Intelligence, Critical Damage, Action Speed Multiplier | Arcane Resistance |
| Demonic Abyss | Flesh Harvester | Harvester's Hook | Attack Damage, Attack Speed, Critical Chance, Critical Damage | Bleed Resistance |
| Demonic Abyss | Overlord | Overlord's Signet | Strength, Arcane Power, Physical Resistance, Willpower | Holy Resistance |

## Test items

The runtime catalog retains Crypt Relic and Guard Charm as test items excluded from ordinary drops. The Salvage definition exists as a separate asset outside the runtime catalog.

| Item | Positive rolls | Negative rolls |
| --- | --- | --- |
| Crypt Relic | One roll from Test Strong (Strength) and Test Sturdy (Maximum Health) at Common through Legendary | One Test Heavy (reduced Attack Speed) at Rare through Legendary |
| Guard Charm | One Test Sturdy (Maximum Health) at Common through Legendary | One Test Heavy (reduced Attack Speed) at Common through Legendary |
| Salvage | One Test Sturdy (Maximum Health) at Unique | One Test Heavy (reduced Attack Speed) at Unique |
