# Hero unique items

## Content contract

Hero items are repeatable milestone rewards. Each base item has one stable `hero.*` ID, one associated
`HeroClass`, a Unique rarity tier, and level-scaled affixes. The milestone reward supplies the associated
hero's current level when it generates a new instance, allowing later rewards to replace older versions.

`HeroSource` forces `ExcludeFromOrdinaryDrops` in the runtime template. Hero items therefore remain in the
shared item catalog for generation, icon lookup, inventory, saves, and equipment, but never enter credited
enemy drop pools.

## Milestones

Each hero earns one item at levels 10, 20, 30, and every ten levels thereafter. The second item repeats
at the interval in the table below. The item's inspector exposes its metric and interval.

| Hero | Every 10 levels | Combat reward | Initial interval |
| --- | --- | --- | --- |
| Battlebard | Dawnsinger's Brooch | Roadside Songbook | 2,500 damage dealt |
| Cleric | Mother's Radiant Talisman | Valmiran Healer's Satchel | 600 health restored |
| Herald | Seal of the Rite | Soulkeeper's Reliquary | 40 credited kills |
| Knight | Order's Oathbound Brooch | Knight's Field Bandages | 1,000 enemy damage taken |
| Ranger | Fairy-Gifted Bracer | Forest-Bound Charm | 3,000 damage dealt |
| Rogue | Fjarrnok Coin | Hollowstep's Hidden Sheath | 40 credited kills |
| Sorceress | Scholar's Annotated Tome | Vaelira's Arcane Focus | 3,500 damage dealt |
| Warden | Last Watch Lantern | Warden's Pickhead | 1,200 enemy damage taken |

Combat progress counts during active fights. Kills credit the hero who lands the final blow, damage
counts actual health lost, and healing counts health restored to heroes, including the caster.
Training dummies are excluded. Each action that crosses a threshold earns one new copy at the hero's
current level, even if it crosses several thresholds at once. Existing saves begin earning level items
at their next threshold.

Combat totals and earned milestones persist in the campaign checkpoint by item ID and follow the
hero across dismissal, recruitment, and New Game Plus. Items go through the existing earned Unique
queue and appear in the next victory reward window. Earned items survive defeat and reload.

## Base set

| Hero | Item | Stable ID | Affix identity |
| --- | --- | --- | --- |
| Battlebard | Dawnsinger's Brooch | `hero.battlebard.dawnsingers-brooch` | Dexterity, Intelligence, Luck |
| Battlebard | Roadside Songbook | `hero.battlebard.roadside-songbook` | Attack Speed, Action Speed, Maximum Stamina |
| Cleric | Mother's Radiant Talisman | `hero.cleric.mothers-radiant-talisman` | Faith, Holy Power, Healing Efficiency |
| Cleric | Valmiran Healer's Satchel | `hero.cleric.valmiran-healers-satchel` | Healing Efficiency, Maximum Health, Health Regeneration |
| Herald | Seal of the Rite | `hero.herald.seal-of-the-rite` | Intelligence, Faith, Curse Resistance |
| Herald | Soulkeeper's Reliquary | `hero.herald.soulkeepers-reliquary` | Willpower, Holy Power, Maximum Health |
| Knight | Knight's Field Bandages | `hero.knight.knights-field-bandages` | Vitality, Maximum Health, Health Regeneration |
| Knight | Order's Oathbound Brooch | `hero.knight.orders-oathbound-brooch` | Strength, Willpower, Physical Resistance |
| Ranger | Fairy-Gifted Bracer | `hero.ranger.fairy-gifted-bracer` | Dexterity, Attack Speed, Critical Chance |
| Ranger | Forest-Bound Charm | `hero.ranger.forest-bound-charm` | Endurance, Poison Resistance, Dodge Chance |
| Rogue | Fjarrnok Coin | `hero.rogue.fjarrnok-coin` | Luck, Discovery, Critical Chance |
| Rogue | Hollowstep's Hidden Sheath | `hero.rogue.hollowsteps-hidden-sheath` | Dexterity, Critical Damage, Dodge Chance |
| Sorceress | Scholar's Annotated Tome | `hero.sorceress.scholars-annotated-tome` | Intelligence, Arcane Power, Willpower |
| Sorceress | Vaelira's Arcane Focus | `hero.sorceress.vaeliras-arcane-focus` | Arcane Power, Critical Damage, Action Speed |
| Warden | Last Watch Lantern | `hero.warden.last-watch-lantern` | Constitution, Physical Resistance, Maximum Stamina |
| Warden | Warden's Pickhead | `hero.warden.wardens-pickhead` | Strength, Attack Damage, Endurance |

Each item uses its dedicated existing hero-item icon and rolls all three listed positive affixes without a
drawback. The catalog test enforces two valid Unique items per hero, scaling, icon resolution, and ordinary
drop exclusion.
