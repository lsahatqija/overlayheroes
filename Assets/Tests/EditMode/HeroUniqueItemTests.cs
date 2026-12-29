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
    public sealed class HeroUniqueItemTests
    {
        [Test]
        public void CatalogContainsTwoValidScalingUniquesForEveryHero()
        {
            ItemCatalogAsset assets = RuntimeAssets.Catalog.items;
            var heroItems = assets.BaseItems.Where(item => item.HeroSource != HeroClass.None).ToArray();

            Assert.That(heroItems, Has.Length.EqualTo(16));
            foreach (HeroClass hero in Enum.GetValues(typeof(HeroClass)))
            {
                if (hero == HeroClass.None) continue;
                var items = heroItems.Where(item => item.HeroSource == hero).ToArray();
                Assert.That(items, Has.Length.EqualTo(2), hero.ToString());
                Assert.That(items.Single(item => item.HeroMilestoneMetric == HeroMilestoneMetric.Level)
                    .HeroMilestoneInterval, Is.EqualTo(10), hero.ToString());
                Assert.That(items.Single(item => item.HeroMilestoneMetric != HeroMilestoneMetric.Level)
                    .HeroMilestoneMetric, Is.Not.EqualTo(HeroMilestoneMetric.None), hero.ToString());
            }

            var catalog = assets.CreateCatalog();
            foreach (ItemBaseAsset asset in heroItems)
            {
                Assert.That(asset.DropSource, Is.EqualTo(EnemyClass.None), asset.name);
                Assert.That(ItemAuthoringValidation.Validate(asset), Is.Empty, asset.name);
                ItemTemplate template = catalog.FindBase(asset.ItemId).Template;
                Assert.That(template.ExcludeFromOrdinaryDrops, Is.True, asset.name);
                for (ItemRarity rarity = ItemRarity.Common; rarity <= ItemRarity.Legendary; rarity++)
                    Assert.That(template.TryGetTier(rarity, out _), Is.False, $"{asset.name}: {rarity}");
                Assert.That(template.TryGetTier(ItemRarity.Unique, out _), Is.True, asset.name);

                var low = new ItemGenerator(catalog, new SeededRandomSource(123)).GenerateUnique(asset.ItemId, 1);
                var high = new ItemGenerator(catalog, new SeededRandomSource(123)).GenerateUnique(asset.ItemId, 100);
                Assert.That(low.effects, Has.Count.EqualTo(3), asset.name);
                Assert.That(assets.ResolveIcon(low), Is.Not.Null, asset.name);
                Assert.That(high.effects.SelectMany(effect => effect.modifiers).Select(modifier => modifier.value),
                    Is.All.GreaterThan(0));
                for (int i = 0; i < low.effects.Count; i++)
                    Assert.That(high.effects[i].modifiers[0].value,
                        Is.GreaterThan(low.effects[i].modifiers[0].value), asset.name);
            }
        }

        [Test]
        public void HeroAssociationForcesOrdinaryDropExclusion()
        {
            ItemBaseAsset original = RuntimeAssets.Catalog.items.BaseItems
                .First(item => item.HeroSource != HeroClass.None);
            ItemBaseAsset copy = UnityEngine.Object.Instantiate(original);
            try
            {
                var serialized = new SerializedObject(copy);
                serialized.FindProperty("excludeFromOrdinaryDrops").boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                Assert.That(copy.CreateDefinition().Template.ExcludeFromOrdinaryDrops, Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }
    }
}
