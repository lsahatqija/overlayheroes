using System;
using NUnit.Framework;
using OverlayHeroes.Combat;
using OverlayHeroes.Loadouts;
using OverlayHeroes.Runtime;
using UnityEditor;
using UnityEngine;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class ItemGenerationTests
    {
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
            Assert.That(item.essenceSaleValue, Is.EqualTo(40));
            Assert.That(item.effects.Count, Is.EqualTo(3));
            Assert.That(item.effects[0].modifiers[0].value, Is.EqualTo(8));
            Assert.That(item.effects[1].modifiers[0].value, Is.EqualTo(1.44).Within(0.0001));
            Assert.That(item.effects[2].modifiers[0].value, Is.EqualTo(-8));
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
            Assert.That(item.effects[0].modifiers[0].value, Is.EqualTo(7));
            Assert.That(item.effects[0].activation, Is.EqualTo(EffectActivation.Triggered));
            Assert.That(item.effects[0].charges, Is.EqualTo(2));
            Assert.That(item.effects[0].cooldownSeconds, Is.EqualTo(5));
        }

        [Test]
        public void UniqueRequiresItsEventEntryPointAndAnEligibleTemplate()
        {
            var unique = Tier(ItemRarity.Unique, 1, Effect("strength", CombatStat.Strength, 2));
            var generator = Generator(new FixedRandom(0, 0, 1, 0), unique);
            Assert.Throws<ArgumentOutOfRangeException>(() => generator.GenerateOrdinary("fixture", ItemRarity.Unique, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => generator.GenerateUnique("fixture", 0));
            Assert.Throws<ArgumentException>(() => generator.GenerateUnique("missing", 1));
            Assert.Throws<ArgumentException>(() => generator.GenerateOrdinary("fixture", ItemRarity.Legendary, 1));

            RolledItem first = generator.GenerateUnique("fixture", 1);
            RolledItem second = generator.GenerateUnique("fixture", 2);
            Assert.That(first.rarity, Is.EqualTo(ItemRarity.Unique));
            Assert.That(second.instanceId, Is.Not.EqualTo(first.instanceId));
            Assert.That(second.iconId, Is.Not.EqualTo(first.iconId));
            Assert.That(second.effects[0].modifiers[0].value, Is.EqualTo(3));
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
                authoredAffix.FindProperty("nameKey").stringValue = "fixture.prefix";
                authoredAffix.ApplyModifiedPropertiesWithoutUndo();

                var itemBase = ScriptableObject.CreateInstance<ItemBaseAsset>();
                string itemPath = folder + "/Base.asset";
                AssetDatabase.CreateAsset(itemBase, itemPath);
                var authored = new SerializedObject(itemBase);
                authored.FindProperty("itemId").stringValue = "fixture";
                authored.FindProperty("nameKey").stringValue = "fixture.name";
                authored.FindProperty("levelScaling").floatValue = 0.5f;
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
                SetTier(tiers.GetArrayElementAtIndex(0), ItemRarity.Common, affix, 1, 2);
                SetTier(tiers.GetArrayElementAtIndex(1), ItemRarity.Rare, affix, 2, 4);
                authored.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                Resources.UnloadAsset(itemBase);
                itemBase = AssetDatabase.LoadAssetAtPath<ItemBaseAsset>(itemPath);

                RolledItem common = GenerateFromAsset(itemBase, ItemRarity.Common, 1);
                RolledItem rare = GenerateFromAsset(itemBase, ItemRarity.Rare, 2);
                Assert.That(common.effects[0].modifiers[0].value, Is.EqualTo(2));
                Assert.That(rare.effects[0].modifiers[0].value, Is.EqualTo(12));
                Assert.That(itemBase.ResolveIcon(rare.iconId), Is.EqualTo(rareIcon));

                authored = new SerializedObject(itemBase);
                authored.FindProperty("essenceSaleValue").intValue = 20;
                SerializedProperty rareTier = authored.FindProperty("rarityTiers").GetArrayElementAtIndex(1);
                rareTier.FindPropertyRelative("positiveCount").intValue = 3;
                authored.ApplyModifiedPropertiesWithoutUndo();
                RolledItem next = GenerateFromAsset(itemBase, ItemRarity.Rare, 2);
                RolledItem restored = JsonUtility.FromJson<RolledItem>(JsonUtility.ToJson(rare));
                Assert.That(next.essenceSaleValue, Is.EqualTo(30));
                Assert.That(next.effects[0].modifiers[0].value, Is.EqualTo(18));
                Assert.That(restored.instanceId, Is.EqualTo(rare.instanceId));
                Assert.That(restored.essenceSaleValue, Is.EqualTo(15));
                Assert.That(restored.effects[0].modifiers[0].value, Is.EqualTo(12));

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

        private static void SetTier(SerializedProperty tier, ItemRarity rarity, ItemAffixAsset affix, int count, float value)
        {
            tier.FindPropertyRelative("rarity").enumValueIndex = (int)rarity;
            tier.FindPropertyRelative("saleMultiplier").floatValue = 1;
            tier.FindPropertyRelative("positiveCount").intValue = count;
            SerializedProperty pool = tier.FindPropertyRelative("positiveEffects");
            pool.arraySize = 1;
            SerializedProperty entry = pool.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("affix").objectReferenceValue = affix;
            entry.FindPropertyRelative("weight").floatValue = 1;
            SerializedProperty modifiers = entry.FindPropertyRelative("tierModifiers");
            modifiers.arraySize = 1;
            modifiers.GetArrayElementAtIndex(0).FindPropertyRelative("value").floatValue = value;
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
            var template = new ItemTemplate(new[] { "first", "second" }, 10, 0.5f, tiers);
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
