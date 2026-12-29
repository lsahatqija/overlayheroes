using System;
using System.Linq;
using NUnit.Framework;
using OverlayHeroes.Combat;
using OverlayHeroes.EditorTools;
using OverlayHeroes.Loadouts;
using OverlayHeroes.Runtime;
using UnityEditor;
using UnityEngine;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class ItemGenerationTests
    {
        private const string FixtureCatalog = "Assets/Tests/EditMode/ItemFixtures/Catalog.asset";

        [TestCase(0, "Ring")]
        [TestCase(1, "Brittle Ring")]
        [TestCase(2, "Brittle Ring of Vigor")]
        [TestCase(3, "Brittle Ring of Warded Vigor")]
        [TestCase(4, "Brittle Ring of Warded Vigor and Taint")]
        public void ItemNameUsesAffixOrderRegardlessOfLegacyKind(int count, string expected)
        {
            var item = new RolledItem { nameKey = "Ring" };
            var effects = new[]
            {
                new RolledItemEffect { prefixName = "Brittle", suffixName = "Frailty", kind = ItemAffixKind.Suffix },
                new RolledItemEffect { prefixName = "Robust", suffixName = "Vigor", kind = ItemAffixKind.Prefix },
                new RolledItemEffect { prefixName = "Warded", suffixName = "Warding", kind = ItemAffixKind.Prefix },
                new RolledItemEffect { prefixName = "Tainted", suffixName = "Taint", kind = ItemAffixKind.Suffix }
            };
            for (int i = 0; i < count; i++)
                item.effects.Add(effects[i]);

            var restored = JsonUtility.FromJson<RolledItem>(JsonUtility.ToJson(item));
            Assert.That(ItemInspectorView.DisplayName(restored), Is.EqualTo(expected));
        }

        [Test]
        public void LegacyItemNameUsesSavedNameFragments()
        {
            var item = new RolledItem { nameKey = "Ring" };
            item.effects.Add(new RolledItemEffect { nameKey = "Sturdy", kind = ItemAffixKind.Prefix });
            item.effects.Add(new RolledItemEffect { nameKey = "of Slowness", kind = ItemAffixKind.Suffix });
            Assert.That(ItemInspectorView.DisplayName(item), Is.EqualTo("Sturdy Ring of Slowness"));
        }

        [Test]
        public void AuthoredCatalogUsesWeightedPoolsAndPreservesDisabledTierSettings()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalogAsset>(FixtureCatalog);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(ItemAuthoringValidation.Validate(catalog), Is.Empty);
            var generator = new ItemGenerator(catalog.CreateCatalog(), new FixedRandom(0, 0, 1, 0, 0, 0));
            var common = generator.GenerateOrdinary("fixture.authoring", ItemRarity.Common, 1);
            var rare = generator.GenerateOrdinary("fixture.authoring", ItemRarity.Rare, 50);
            Assert.That(common.iconId, Is.EqualTo("first"));
            Assert.That(common.effects.Count, Is.EqualTo(1));
            Assert.That(rare.iconId, Is.EqualTo("second"));
            Assert.That(catalog.ResolveIcon(rare), Is.Not.Null);
            Assert.That(rare.essenceSaleValue, Is.EqualTo(21));
            Assert.That(rare.effects.Count, Is.EqualTo(2));
            Assert.That(rare.effects[0].kind, Is.EqualTo(ItemAffixKind.Prefix));
            Assert.That(rare.effects[0].modifiers[0].value, Is.EqualTo(4 * 1.21275f).Within(0.0001));
            Assert.That(rare.effects[1].kind, Is.EqualTo(ItemAffixKind.Suffix));
            Assert.That(rare.effects[1].modifiers[0].value, Is.EqualTo(-3 * 1.05f * 1.05f).Within(0.0001));
            var weighted = new ItemGenerator(catalog.CreateCatalog(), new FixedRandom(0, .75f, .85f, 0))
                .GenerateOrdinary("fixture.authoring", ItemRarity.Rare, 50);
            Assert.That(weighted.effects[0].effectId, Is.EqualTo("fixture.prefix"));
            Assert.That(weighted.effects[1].effectId, Is.EqualTo("fixture.rare-prefix"));

            var copy = UnityEngine.Object.Instantiate(catalog.BaseItems[0]);
            try
            {
                using var authored = new SerializedObject(copy);
                var tier = authored.FindProperty("rarityTiers").GetArrayElementAtIndex(1);
                var disabled = tier.FindPropertyRelative("disabled");
                disabled.boolValue = true;
                authored.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(copy.CreateDefinition().Template.TryGetTier(ItemRarity.Rare, out _), Is.False);
                disabled.boolValue = false;
                authored.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(copy.CreateDefinition().Template.TryGetTier(ItemRarity.Rare, out var restored), Is.True);
                Assert.That(restored.Positive.Count, Is.EqualTo(2));
                Assert.That(restored.Positive.Entries[0].Weight, Is.EqualTo(4));
                Assert.That(restored.Negative.Count, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        [Test]
        public void AuthoringValidationReportsSeveralFieldAndPoolErrorsTogether()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalogAsset>(FixtureCatalog);
            var copy = UnityEngine.Object.Instantiate(catalog.BaseItems[0]);
            try
            {
                using var authored = new SerializedObject(copy);
                authored.FindProperty("essenceSaleValue").intValue = -1;
                authored.FindProperty("icons").GetArrayElementAtIndex(0)
                    .FindPropertyRelative("sprite").objectReferenceValue = null;
                var tier = authored.FindProperty("rarityTiers").GetArrayElementAtIndex(0);
                tier.FindPropertyRelative("negativeCount").intValue = -1;
                var entry = tier.FindPropertyRelative("positiveEffects").GetArrayElementAtIndex(0);
                entry.FindPropertyRelative("affix").objectReferenceValue = null;
                entry.FindPropertyRelative("weight").floatValue = 0;
                authored.ApplyModifiedPropertiesWithoutUndo();

                Assert.That(ItemAuthoringValidation.Validate(copy), Is.EquivalentTo(new[]
                {
                    "Base cost must be zero or greater.",
                    "Icon 1 needs a sprite.",
                    "Common: Weight for positive pool entry 1 must be finite and greater than zero.",
                    "Common: Assign an affix to positive pool entry 1.",
                    "Common: A nonzero positive count needs at least one valid affix.",
                    "Common: The negative count cannot be negative."
                }));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        [Test]
        public void RuntimeBossRewardResolvesItsIconAndAllRarityFrames()
        {
            var content = RuntimeAssets.Catalog;
            Assert.That(content.itemRaritySlots, Has.Length.EqualTo(6));
            foreach (Sprite frame in content.itemRaritySlots)
                Assert.That(frame != null, Is.True);
            var generator = new ItemGenerator(content.items.CreateCatalog(), new FixedRandom(0, 0, 0, 0, 0));
            RolledItem item = generator.GenerateUnique("boss.crypt-golems-core", 1);
            Assert.That(content.items.ResolveIcon(item) != null, Is.True);
            Assert.That(item.effects.Count, Is.EqualTo(4));
        }

        [Test]
        public void PlayableFixturesCoverOrdinaryRaritiesAndRollHealthAndSpeedModifiers()
        {
            var items = RuntimeAssets.Catalog.items;
            Assert.That(ItemAuthoringValidation.Validate(items), Is.Empty);
            var catalog = items.CreateCatalog();
            for (ItemRarity rarity = ItemRarity.Common; rarity <= ItemRarity.Legendary; rarity++)
            {
                var generator = new ItemGenerator(catalog, new FixedRandom(0, 0, 0));
                var charm = generator.GenerateOrdinary("fixture.guard-charm", rarity, 10);
                var health = charm.effects[0].modifiers[0];
                var speed = charm.effects[1].modifiers[0];
                Assert.That(items.ResolveIcon(charm), Is.Not.Null);
                Assert.That(health.stat, Is.EqualTo(CombatStat.MaximumHealth));
                Assert.That(health.value, Is.GreaterThan(0));
                Assert.That(speed.stat, Is.EqualTo(CombatStat.AttackSpeed));
                Assert.That(speed.value, Is.LessThan(0));

                var relic = new ItemGenerator(catalog, new FixedRandom(0, 0, 0))
                    .GenerateOrdinary("fixture.crypt-relic", rarity, 10);
                Assert.That(items.ResolveIcon(relic), Is.Not.Null);
                Assert.That(relic.effects[0].modifiers[0].stat, Is.EqualTo(CombatStat.Strength));
                Assert.That(relic.effects.Count, Is.EqualTo(rarity >= ItemRarity.Rare ? 2 : 1));
            }
        }

        [Test]
        public void OrdinaryItemsRollDistinctAffixesAndShareTheirIconPoolAcrossRarities()
        {
            var items = RuntimeAssets.Catalog.items;
            var catalog = items.CreateCatalog();
            var ordinaryItems = items.BaseItems
                .Where(item => catalog.FindBase(item.ItemId).Template.TryGetTier(ItemRarity.Common, out _) &&
                    !catalog.FindBase(item.ItemId).Template.ExcludeFromOrdinaryDrops)
                .ToArray();
            var equipmentIds = new[]
            {
                "boots", "breastplate", "gloves", "helm", "potion", "ring", "scroll", "sword", "talisman", "tome"
            };
            var worldFolders = new[]
            {
                ("candle", "Candle"), ("coin", "Coin"), ("gemstone", "Gemstone"), ("herb-fungus", "Herb_Fungus"),
                ("key", "Key"), ("lantern", "Lantern"), ("map", "Map"), ("monster-trophy", "Monster_Trophy"),
                ("relic-fragment", "Relic_Fragment"), ("tool", "Tool")
            };
            Assert.That(ordinaryItems.Select(item => item.ItemId),
                Is.EquivalentTo(equipmentIds.Concat(worldFolders.Select(folder => folder.Item1))));

            foreach (var item in ordinaryItems)
            {
                var iconIds = catalog.FindBase(item.ItemId).Template.IconIds;
                string worldFolder = worldFolders.FirstOrDefault(folder => folder.Item1 == item.ItemId).Item2;
                if (worldFolder == null)
                {
                    Assert.That(iconIds, Is.EquivalentTo(new[] { "basic", "mercantile", "magical", "heroic", "imperial", "gothic" }));
                }
                else
                {
                    string path = $"Assets/Classic_RPG_GUI/Items/World_Item_Icons/{worldFolder}";
                    var expectedIcons = AssetDatabase.FindAssets("t:Texture2D", new[] { path })
                        .Select(AssetDatabase.GUIDToAssetPath);
                    Assert.That(iconIds.Select(id => AssetDatabase.GetAssetPath(item.ResolveIcon(id))),
                        Is.EquivalentTo(expectedIcons));
                }
                float? drawbackValue = null;
                for (ItemRarity rarity = ItemRarity.Common; rarity <= ItemRarity.Legendary; rarity++)
                {
                    int positiveCount = rarity < ItemRarity.Rare ? 1 : rarity == ItemRarity.Legendary ? 3 : 2;
                    for (int index = 0; index < iconIds.Count; index++)
                    {
                        float iconDraw = (index + 0.5f) / iconIds.Count;
                        var clean = new ItemGenerator(catalog, new FixedRandom(iconDraw, 0, 0, 0, 0))
                            .GenerateOrdinary(item.ItemId, rarity, 10);
                        Assert.That(clean.effects.Count, Is.EqualTo(positiveCount));
                        Assert.That(clean.iconId, Is.EqualTo(iconIds[index]));
                        Assert.That(items.ResolveIcon(clean), Is.Not.Null);
                    }
                    if (rarity < ItemRarity.Rare) continue;

                    var mixed = new ItemGenerator(catalog, new FixedRandom(1, 1, 0, 0, 0, 0))
                        .GenerateOrdinary(item.ItemId, rarity, 10);
                    Assert.That(mixed.iconId, Is.EqualTo(iconIds[iconIds.Count - 1]));
                    Assert.That(mixed.effects.Count, Is.EqualTo(positiveCount + (rarity == ItemRarity.Epic ? 2 : 1)));
                    var drawback = mixed.effects[mixed.effects.Count - 1];
                    float value = drawback.modifiers[0].value;
                    Assert.That(value, Is.LessThan(0));
                    drawbackValue ??= value;
                    Assert.That(value, Is.EqualTo(drawbackValue.Value));
                }
            }
        }

        [Test]
        public void EnemySignatureItemsRollOnlyForTheirSourceAtRareThroughLegendary()
        {
            var items = RuntimeAssets.Catalog.items;
            var catalog = items.CreateCatalog();
            var signatures = items.BaseItems.Where(item => item.DropSource != EnemyClass.None).ToArray();
            Assert.That(signatures.Select(item => item.DropSource), Is.EquivalentTo(new[]
            {
                EnemyClass.Acolyte, EnemyClass.SkeletonArcher, EnemyClass.SkeletonSoldier, EnemyClass.Ghoul, EnemyClass.Wraith,
                EnemyClass.BogZombie, EnemyClass.Drowner, EnemyClass.FungalFey, EnemyClass.SwampHag, EnemyClass.PlagueRat,
                EnemyClass.HollowcapSentinel, EnemyClass.FungalMage, EnemyClass.FungalThrall, EnemyClass.ZombieBara,
                EnemyClass.Sorcerer, EnemyClass.Succubus, EnemyClass.Hellhound, EnemyClass.HellKnight, EnemyClass.Imp,
                EnemyClass.Jailer, EnemyClass.Incubus
            }));
            var sources = signatures.ToDictionary(item => item.ItemId, item => item.DropSource);
            var settings = new ItemDropSettings();
            RolledItem Roll(EnemyClass enemy, float rarityDraw, float drawbackDraw) =>
                new CombatItemDrops(catalog, settings, new FixedRandom(0, rarityDraw, 1, 0, drawbackDraw, 0, 0, 0, 0), sources)
                    .Roll(new EnemyDropInput(enemy, 10, null));

            var tiers = new[]
            {
                (ItemRarity.Rare, .05f, 2, 3), (ItemRarity.Epic, .015f, 2, 4), (ItemRarity.Legendary, 0f, 3, 4)
            };
            foreach (var item in signatures)
            {
                var template = catalog.FindBase(item.ItemId).Template;
                Assert.That(template.TryGetTier(ItemRarity.Common, out _), Is.False);
                Assert.That(template.TryGetTier(ItemRarity.Uncommon, out _), Is.False);
                Assert.That(template.TryGetTier(ItemRarity.Unique, out _), Is.False);
                Assert.That(sources.ContainsKey(Roll(item.DropSource, .2f, 0).itemTypeId), Is.False);
                float? drawback = null;
                foreach (var (rarity, draw, cleanCount, mixedCount) in tiers)
                {
                    var clean = Roll(item.DropSource, draw, 0);
                    var mixed = Roll(item.DropSource, draw, 1);
                    Assert.That(clean.itemTypeId, Is.EqualTo(item.ItemId));
                    Assert.That(mixed.itemTypeId, Is.EqualTo(item.ItemId));
                    Assert.That(clean.rarity, Is.EqualTo(rarity));
                    Assert.That(clean.effects.Count, Is.EqualTo(cleanCount));
                    Assert.That(mixed.effects.Count, Is.EqualTo(mixedCount));
                    Assert.That(AssetDatabase.GetAssetPath(items.ResolveIcon(clean)),
                        Does.StartWith("Assets/Classic_RPG_GUI/Items/Character_Item_Icons/"));
                    float value = mixed.effects.Last().modifiers[0].value;
                    Assert.That(value, Is.LessThan(0));
                    drawback ??= value;
                    Assert.That(value, Is.EqualTo(drawback.Value));
                }
            }
            foreach (var (_, draw, _, _) in tiers)
                Assert.That(sources.ContainsKey(Roll(EnemyClass.Lich, draw, 0).itemTypeId), Is.False);
        }

        [TestCase(0f, ItemRarity.Common)]
        [TestCase(1f, ItemRarity.Unique)]
        public void ChaosRollsTenIndependentItemsIncludingRestrictedUniques(float draw, ItemRarity expected)
        {
            var ordinary = new ItemBaseDefinition("ordinary", "ordinary", null,
                new ItemTemplate(new[] { "icon" }, 10, 1f, new[] { Tier(ItemRarity.Common, 0) }));
            var unique = new ItemBaseDefinition("unique", "unique", null,
                new ItemTemplate(new[] { "icon" }, 10, 1f, new[] { Tier(ItemRarity.Unique, 0) },
                    excludeFromOrdinaryDrops: true));
            var drops = new CombatItemDrops(new ItemCatalog(new[] { ordinary, unique }, null, null),
                new ItemDropSettings(), new FixedRandom(Enumerable.Repeat(draw, 100).ToArray()));

            var rewards = drops.GenerateChaosItems(7);
            Assert.That(rewards.Length, Is.EqualTo(10));
            Assert.That(rewards.Select(item => item.instanceId).Distinct().Count(), Is.EqualTo(10));
            Assert.That(rewards.All(item => item.rarity == expected && item.level == 7), Is.True);
        }

        [Test]
        public void CombatDropAddsBaseChanceAfterDiscoveryScalingAndUsesLuckForRarity()
        {
            var settings = new ItemDropSettings
            {
                uncreditedDiscovery = 0.004f,
                discoveryMultiplier = 2f,
                luckRarityBonus = 0.02f
            };
            CombatItemDrops Roller(params float[] draws)
            {
                var template = new ItemTemplate(new[] { "icon" }, 10, 1f, new[]
                {
                    Tier(ItemRarity.Common, 0), Tier(ItemRarity.Legendary, 0), Tier(ItemRarity.Unique, 0)
                });
                var item = new ItemBaseDefinition("fixture", "fixture", null, template);
                return new CombatItemDrops(new ItemCatalog(new[] { item }, null, null),
                    settings, new FixedRandom(draws));
            }

            var credited = new EnemyDropInput(default, 23, new DropStats(.25f, 0f));
            Assert.That(Roller(.61f).Roll(credited), Is.Null);
            var lucky = new EnemyDropInput(default, 23, new DropStats(.25f, 100f));
            Assert.That(Roller(.61f).Roll(lucky), Is.Null);
            Assert.That(Roller(.55f, .5f, 0, 0).Roll(credited).rarity, Is.EqualTo(ItemRarity.Common));
            RolledItem rolled = Roller(.55f, .5f, 0, 0).Roll(lucky);
            Assert.That(rolled.rarity, Is.EqualTo(ItemRarity.Legendary));
            RolledItem forced = Roller(.5f, 0, 0).GenerateGuaranteed(lucky);
            Assert.That(forced.rarity, Is.EqualTo(ItemRarity.Legendary));
            Assert.That(forced.level, Is.EqualTo(23));
            Assert.That(rolled.level, Is.EqualTo(23));

            var uncredited = new EnemyDropInput(default, 12, null);
            Assert.That(Roller(.11f).Roll(uncredited), Is.Null);
            Assert.That(Roller(.105f, .9f, 0, 0).Roll(uncredited).level, Is.EqualTo(12));
            Assert.That(Roller(0).GenerateUnique("fixture", 14).rarity, Is.EqualTo(ItemRarity.Unique));
            Assert.That(Roller().GenerateUnique("ineligible", 14), Is.Null);
        }

        [Test]
        public void RollsSelectedTierWithReplacementAndStacksAcrossPools()
        {
            ItemEffectRoll strength = Effect("strength", CombatStat.Strength, 2);
            ItemEffectRoll speed = Effect("speed", CombatStat.AttackSpeed, 1.1f, ModifierOperation.Multiply);
            var common = Tier(ItemRarity.Common, 1, strength);
            var rare = new ItemTierDefinition(ItemRarity.Rare, new ItemEffectPool(3,
                new[] { Effect("strength", CombatStat.Strength, 4), speed }),
                new ItemEffectPool(2, new[] { Effect("stamina", CombatStat.MaximumStamina, -2) }), 2);
            var generator = Generator(new FixedRandom(1, 0, 0.8f, 0.8f, 0, 0), common, rare);

            RolledItem item = generator.GenerateOrdinary("fixture", ItemRarity.Rare, 3);
            Assert.That(item.iconId, Is.EqualTo("second"));
            Assert.That(item.level, Is.EqualTo(3));
            Assert.That(item.essenceSaleValue, Is.EqualTo(20));
            Assert.That(item.effects.Count, Is.EqualTo(3));
            Assert.That(item.effects[0].modifiers[0].value, Is.EqualTo(4 * 1.003).Within(0.0001));
            Assert.That(item.effects[1].modifiers[0].value, Is.EqualTo(Math.Pow(1.1 * 1.003, 2)).Within(0.0001));
            Assert.That(item.effects[2].modifiers[0].value, Is.EqualTo(-4 * 1.003).Within(0.0001));
            Assert.That(item.effects[2].kind, Is.EqualTo(ItemAffixKind.Suffix));
        }

        [Test]
        public void SameEffectInBothPoolsKeepsOneEntryAndItsConditionalParameters()
        {
            var tier = new ItemTierDefinition(ItemRarity.Epic,
                new ItemEffectPool(2, new[] { Effect("conditional", CombatStat.Luck, 2) }),
                new ItemEffectPool(1, new[] { Effect("conditional", CombatStat.Luck, 3) }), 1);
            RolledItem item = Generator(new FixedRandom(0, 0, 0, 0), tier)
                .GenerateOrdinary("fixture", ItemRarity.Epic, 1);
            Assert.That(item.effects.Count, Is.EqualTo(1));
            Assert.That(item.effects[0].modifiers[0].value, Is.EqualTo(7 * 1.001).Within(0.0001));
            Assert.That(item.effects[0].activation, Is.EqualTo(EffectActivation.Triggered));
            Assert.That(item.effects[0].charges, Is.EqualTo(2));
            Assert.That(item.effects[0].cooldownSeconds, Is.EqualTo(5));
        }

        [Test]
        public void UniqueRequiresItsEventEntryPointAndAnEligibleTemplate()
        {
            var unique = Tier(ItemRarity.Unique, 1, Effect("strength", CombatStat.Strength, 2),
                Effect("luck", CombatStat.Luck, 4));
            var legendary = Tier(ItemRarity.Legendary, 0);
            var generator = Generator(new FixedRandom(0, 0, 1, 0, 0, 1, 0), unique, legendary);
            Assert.Throws<ArgumentOutOfRangeException>(() => generator.GenerateOrdinary("fixture", ItemRarity.Unique, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => generator.GenerateUnique("fixture", 0));
            Assert.Throws<ArgumentException>(() => generator.GenerateUnique("missing", 1));
            Assert.Throws<ArgumentException>(() => generator.GenerateOrdinary("fixture", ItemRarity.Epic, 1));

            RolledItem first = generator.GenerateUnique("fixture", 1);
            RolledItem second = generator.GenerateUnique("fixture", 2);
            Assert.That(first.rarity, Is.EqualTo(ItemRarity.Unique));
            Assert.That(second.instanceId, Is.Not.EqualTo(first.instanceId));
            Assert.That(second.iconId, Is.Not.EqualTo(first.iconId));
            Assert.That(second.effects[0].modifiers[0].value, Is.EqualTo(2 * 1.002).Within(0.0001));
            RolledItem differentEffect = generator.GenerateUnique("fixture", 1);
            Assert.That(differentEffect.level, Is.EqualTo(first.level));
            Assert.That(differentEffect.effects[0].effectId, Is.EqualTo("luck"));
            RolledItem ordinary = generator.GenerateOrdinary("fixture", ItemRarity.Legendary, 1);
            Assert.That(ordinary.rarity, Is.EqualTo(ItemRarity.Legendary));
        }

        [TestCase(ModifierOperation.Add, 10f)]
        [TestCase(ModifierOperation.Multiply, 1.2f)]
        public void EpicLevelFiftyScalesTheAuthoredModifierValue(ModifierOperation operation, float value)
        {
            var epic = new ItemTierDefinition(ItemRarity.Epic,
                new ItemEffectPool(1, new[] { Effect("strength", CombatStat.Strength, value, operation) }),
                new ItemEffectPool(0, null), 2, 1.1f);
            var template = new ItemTemplate(new[] { "first" }, 100, 1.05f, new[] { epic });
            var definition = new ItemBaseDefinition("fixture", "fixture.name", null, template);
            var generator = new ItemGenerator(new ItemCatalog(new[] { definition }, null, null), new FixedRandom(0, 0));

            RolledItem item = generator.GenerateOrdinary("fixture", ItemRarity.Epic, 50);

            Assert.That(item.effects[0].modifiers[0].value, Is.EqualTo(value * 1.21275).Within(0.0001));
            Assert.That(item.essenceSaleValue, Is.EqualTo(210));
        }

        [Test]
        public void RejectsInvalidIconsPoolsWeightsAndModifierCombinations()
        {
            Assert.Throws<ArgumentException>(() => new ItemTemplate(Array.Empty<string>(), 0, 0, null));
            Assert.Throws<ArgumentException>(() => new ItemTemplate(new[] { "same", "same" }, 0, 0, null));
            Assert.Throws<ArgumentException>(() => new ItemEffectPool(1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ItemEffectPool(-1, null));
            Assert.Throws<ArgumentException>(() => new ItemEffectRoll(ItemAffixKind.Prefix,
                Effect("strength", CombatStat.Strength, 2).Effect, float.NaN));
            Assert.Throws<ArgumentException>(() => Effect("override", CombatStat.Luck, 2, ModifierOperation.Override));
            Assert.Throws<ArgumentException>(() => Tier(ItemRarity.Common, 2,
                Effect("same", CombatStat.Strength, 2), Effect("same", CombatStat.Dexterity, 2)));
        }

        [Test]
        public void UnityTemplateRoundTripFeedsGenerationAndKeepsExistingRolls()
        {
            string folderName = "__ItemGenerationFixture_" + Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets", folderName);
            string folder = "Assets/" + folderName;
            try
            {
                var affix = ScriptableObject.CreateInstance<ItemAffixAsset>();
                AssetDatabase.CreateAsset(affix, folder + "/Affix.asset");
                var authoredAffix = new SerializedObject(affix);
                authoredAffix.FindProperty("affixId").stringValue = "fixture-affix";
                authoredAffix.FindProperty("prefixName").stringValue = "Restorative";
                authoredAffix.FindProperty("suffixName").stringValue = "Renewal";
                SerializedProperty modifiers = authoredAffix.FindProperty("modifiers");
                modifiers.arraySize = 1;
                SerializedProperty affixValue = modifiers.GetArrayElementAtIndex(0).FindPropertyRelative("value");
                affixValue.floatValue = 2;
                authoredAffix.ApplyModifiedPropertiesWithoutUndo();

                var itemBase = ScriptableObject.CreateInstance<ItemBaseAsset>();
                string itemPath = folder + "/Base.asset";
                AssetDatabase.CreateAsset(itemBase, itemPath);
                var authored = new SerializedObject(itemBase);
                authored.FindProperty("itemId").stringValue = "fixture";
                authored.FindProperty("nameKey").stringValue = "fixture.name";
                authored.FindProperty("levelScaling").floatValue = 1.05f;
                Sprite commonIcon = LoadSlot("Common");
                Sprite rareIcon = LoadSlot("Rare");
                Assert.That(commonIcon, Is.Not.Null);
                Assert.That(rareIcon, Is.Not.Null);
                SerializedProperty icons = authored.FindProperty("icons");
                icons.arraySize = 2;
                SetIcon(icons.GetArrayElementAtIndex(0), "first", commonIcon);
                SetIcon(icons.GetArrayElementAtIndex(1), "second", rareIcon);
                SerializedProperty tiers = authored.FindProperty("rarityTiers");
                tiers.arraySize = 2;
                SetTier(tiers.GetArrayElementAtIndex(0), ItemRarity.Common, affix, 1, 1);
                SetTier(tiers.GetArrayElementAtIndex(1), ItemRarity.Rare, affix, 2, 4);
                authored.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                Resources.UnloadAsset(itemBase);
                itemBase = AssetDatabase.LoadAssetAtPath<ItemBaseAsset>(itemPath);

                ItemTemplate template = itemBase.CreateDefinition().Template;
                Assert.That(template.TryGetTier(ItemRarity.Common, out ItemTierDefinition commonTier), Is.True);
                Assert.That(template.TryGetTier(ItemRarity.Rare, out ItemTierDefinition rareDefinition), Is.True);
                Assert.That(commonTier.Positive.Entries[0].Weight, Is.EqualTo(1));
                Assert.That(rareDefinition.Positive.Entries[0].Weight, Is.EqualTo(4));

                RolledItem common = GenerateFromAsset(itemBase, ItemRarity.Common, 1);
                RolledItem rare = GenerateFromAsset(itemBase, ItemRarity.Rare, 2);
                Assert.That(common.effects[0].modifiers[0].value, Is.EqualTo(2 * 1.05 * 1.001).Within(0.0001));
                Assert.That(rare.effects[0].modifiers[0].value, Is.EqualTo(4 * 1.05 * 1.002 * 1.1).Within(0.0001));
                Assert.That(itemBase.ResolveIcon(rare.iconId), Is.EqualTo(rareIcon));

                affixValue.floatValue = 4;
                authoredAffix.ApplyModifiedPropertiesWithoutUndo();
                authored = new SerializedObject(itemBase);
                authored.FindProperty("essenceSaleValue").intValue = 20;
                SerializedProperty rareTier = authored.FindProperty("rarityTiers").GetArrayElementAtIndex(1);
                authored.ApplyModifiedPropertiesWithoutUndo();
                RolledItem next = GenerateFromAsset(itemBase, ItemRarity.Rare, 2);
                RolledItem nextCommon = GenerateFromAsset(itemBase, ItemRarity.Common, 1);
                RolledItem restored = JsonUtility.FromJson<RolledItem>(JsonUtility.ToJson(rare));
                Assert.That(next.essenceSaleValue, Is.EqualTo(20));
                Assert.That(next.effects[0].modifiers[0].value, Is.EqualTo(8 * 1.05 * 1.002 * 1.1).Within(0.0001));
                Assert.That(nextCommon.effects[0].modifiers[0].value, Is.EqualTo(4 * 1.05 * 1.001).Within(0.0001));
                Assert.That(restored.instanceId, Is.EqualTo(rare.instanceId));
                Assert.That(restored.essenceSaleValue, Is.EqualTo(10));
                Assert.That(restored.effects[0].prefixName, Is.EqualTo("Restorative"));
                Assert.That(restored.effects[0].suffixName, Is.EqualTo("Renewal"));
                Assert.That(restored.effects[0].modifiers[0].value, Is.EqualTo(rare.effects[0].modifiers[0].value));

                rareTier.FindPropertyRelative("negativeCount").intValue = 1;
                authored.ApplyModifiedPropertiesWithoutUndo();
                Assert.Throws<ArgumentException>(() => itemBase.CreateDefinition());
            }
            finally
            {
                AssetDatabase.DeleteAsset(folder);
            }
        }

        private static Sprite LoadSlot(string rarity) => AssetDatabase.LoadAssetAtPath<Sprite>(
            $"Assets/Classic_RPG_GUI/Items/Item_Slots/InventorySlot_{rarity}.png");

        private static void SetIcon(SerializedProperty entry, string id, Sprite sprite)
        {
            entry.FindPropertyRelative("id").stringValue = id;
            entry.FindPropertyRelative("sprite").objectReferenceValue = sprite;
        }

        private static void SetTier(SerializedProperty tier, ItemRarity rarity, ItemAffixAsset affix, int count, float weight)
        {
            tier.FindPropertyRelative("rarity").enumValueIndex = (int)rarity;
            tier.FindPropertyRelative("rankModifier").floatValue = rarity == ItemRarity.Rare ? 1.1f : 1f;
            tier.FindPropertyRelative("saleMultiplier").floatValue = 1;
            tier.FindPropertyRelative("positiveCount").intValue = count;
            SerializedProperty pool = tier.FindPropertyRelative("positiveEffects");
            pool.arraySize = 1;
            SerializedProperty entry = pool.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("affix").objectReferenceValue = affix;
            entry.FindPropertyRelative("weight").floatValue = weight;
        }

        private static RolledItem GenerateFromAsset(ItemBaseAsset asset, ItemRarity rarity, int level)
        {
            var catalog = new ItemCatalog(new[] { asset.CreateDefinition() }, null, null);
            return new ItemGenerator(catalog, new FixedRandom(1, 0, 0, 0))
                .GenerateOrdinary("fixture", rarity, level);
        }

        private static ItemEffectRoll Effect(string id, CombatStat stat, float value,
            ModifierOperation operation = ModifierOperation.Add)
        {
            var effect = new EffectDefinition(id, id, EffectActivation.Triggered,
                new[] { new CombatModifier(id, stat, operation, value, "", ModifierStackingPolicy.Stack) }, 5, 2);
            return new ItemEffectRoll(value < 0 ? ItemAffixKind.Suffix : ItemAffixKind.Prefix, effect, 1);
        }

        private static ItemTierDefinition Tier(ItemRarity rarity, int count, params ItemEffectRoll[] entries) =>
            new ItemTierDefinition(rarity, new ItemEffectPool(count, entries), new ItemEffectPool(0, null), 1);

        private static ItemGenerator Generator(IRandomSource random, params ItemTierDefinition[] tiers)
        {
            var template = new ItemTemplate(new[] { "first", "second" }, 10, 1f, tiers);
            var definition = new ItemBaseDefinition("fixture", "fixture.name", null, template);
            return new ItemGenerator(new ItemCatalog(new[] { definition }, null, null), random);
        }

        private sealed class FixedRandom : IRandomSource
        {
            private readonly float[] values;
            private int next;

            public FixedRandom(params float[] values) => this.values = values;
            public float NextUnit() => values[next++];
        }
    }
}
