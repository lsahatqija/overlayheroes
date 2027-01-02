using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OverlayHeroes.Combat;
using OverlayHeroes.Loadouts;
using OverlayHeroes.Progression;
using OverlayHeroes.Runtime;
using UnityEngine;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class CampaignInventoryTests
    {
        CampaignInventory inventory;
        List<HeroClass> party;
        BigInteger essence;
        bool running;
        long Revision => inventory.Snapshot().Revision;

        [Test]
        public void RecruitmentEligibilityFollowsAuthoredClassAndRosterMembership()
        {
            var root = new GameObject("Recruitment eligibility");
            root.SetActive(false);
            var knightData = ScriptableObject.CreateInstance<HeroData>();
            var clericData = ScriptableObject.CreateInstance<HeroData>();
            try
            {
                knightData.HeroClass = HeroClass.Knight;
                clericData.HeroClass = HeroClass.Cleric;
                knightData.recruitmentEssenceCost = 3;
                clericData.recruitmentEssenceCost = 5;
                Hero CreateHero(HeroData data)
                {
                    var actor = new GameObject(data.HeroClass.ToString());
                    actor.transform.SetParent(root.transform);
                    var hero = actor.AddComponent<Hero>();
                    typeof(Hero).GetField("m_heroData", System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.NonPublic).SetValue(hero, data);
                    return hero;
                }

                var manager = root.AddComponent<HeroManager>();
                Hero knight = CreateHero(knightData);
                Hero duplicate = CreateHero(knightData);
                Hero cleric = CreateHero(clericData);
                var roster = new List<Hero> { knight };
                typeof(HeroManager).GetProperty("party", System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic).SetValue(manager, roster);
                typeof(HeroManager).GetProperty(nameof(HeroManager.m_Party)).SetValue(manager, roster.AsReadOnly());
                var campaign = new CampaignGameMode(null, manager, null, null, new ProgressionPresentationDelays());

                Assert.That(campaign.GetRecruitmentCost(duplicate.gameObject), Is.Null);
                Assert.That(campaign.GetRecruitmentCost(cleric.gameObject), Is.EqualTo(5));
                roster.Add(cleric);
                Assert.That(PartyRetirement.Retire(roster, knight), Is.True);
                Assert.That(campaign.GetRecruitmentCost(duplicate.gameObject), Is.EqualTo(3));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(knightData);
                UnityEngine.Object.DestroyImmediate(clericData);
            }
        }

        [SetUp]
        public void SetUp()
        {
            party = new List<HeroClass> { HeroClass.Knight, HeroClass.Cleric };
            essence = BigInteger.Zero;
            running = true;
            inventory = new CampaignInventory(party.Contains, amount => essence += amount, () => running);
        }

        [Test]
        public void EquipmentAttributesDeriveOnceBeforeDirectModifiers()
        {
            var authored = new ActorStats { s_MaximumHealth = 100f, s_MaximumStamina = 50f, s_AttackDamage = 10f };
            var starting = new Attributes();
            var learned = new Attributes { Strength = 2 };
            var combat = CombatantStateFactory.Create("wearer", CombatFaction.Heroes,
                ActorProgression.Derive(authored, starting, starting, 1), 100f, 50f, false);
            var strength = new RolledItemModifier { stat = CombatStat.Strength, value = 1.5f };
            var attack = new RolledItemModifier
            {
                stat = CombatStat.AttackDamage, operation = ModifierOperation.Multiply, value = 2f
            };
            using var first = combat.Modifiers.Apply(strength.CreateModifier("first"));
            using var second = combat.Modifiers.Apply(attack.CreateModifier("second"));
            void Rebuild(Attributes attributes, int level) => combat.UpdateBaseStats(CombatantStateFactory.ToCombatStats(
                ActorProgression.DeriveWithModifiers(authored, starting, attributes, level, combat.Modifiers)));
            float Expected(Attributes attributes, int level) =>
                ActorProgression.Derive(authored, starting, attributes, level).s_AttackDamage;

            Rebuild(starting, 1);
            Assert.That(combat.GetStat(CombatStat.AttackDamage),
                Is.EqualTo(2f * Expected(new Attributes { Strength = 3 }, 1)));
            Rebuild(learned, 2);
            Rebuild(learned, 2);
            Assert.That(combat.GetStat(CombatStat.AttackDamage),
                Is.EqualTo(2f * Expected(new Attributes { Strength = 4 }, 2)));
            first.Dispose();
            Rebuild(learned, 2);
            Assert.That(combat.GetStat(CombatStat.AttackDamage), Is.EqualTo(2f * Expected(learned, 2)));
            second.Dispose();
            Assert.That(combat.GetStat(CombatStat.AttackDamage), Is.EqualTo(Expected(learned, 2)));
        }

        [Test]
        public void GrantEquipReplaceTransferAndUnequipPreserveOwnership()
        {
            Grant("first");
            Grant("second");
            Grant("third");
            Assert.That(inventory.Grant(Item("first")), Is.False);
            long stale = Revision;
            Assert.That(inventory.Equip(stale, "first", HeroClass.Knight, 0), Is.EqualTo(InventoryCommandResult.Applied));
            Assert.That(inventory.Equip(stale, "second", HeroClass.Knight, 1), Is.EqualTo(InventoryCommandResult.Rejected));
            Assert.That(inventory.Equip(Revision, "second", HeroClass.Knight, 1), Is.EqualTo(InventoryCommandResult.Applied));
            Assert.That(inventory.Equip(Revision, "third", HeroClass.Knight, 2), Is.EqualTo(InventoryCommandResult.Rejected));
            Assert.That(inventory.Equip(Revision, "third", HeroClass.Knight, 0), Is.EqualTo(InventoryCommandResult.Rejected));
            Assert.That(inventory.Equip(Revision, "third", HeroClass.Knight, 0, "first"), Is.EqualTo(InventoryCommandResult.Applied));
            Assert.That(Find("first").hero, Is.EqualTo(HeroClass.None));
            Assert.That(inventory.Equip(Revision, "third", HeroClass.Cleric, 1), Is.EqualTo(InventoryCommandResult.Applied));
            Assert.That(Find("third").hero, Is.EqualTo(HeroClass.Cleric));
            Assert.That(inventory.Unequip(Revision, "third"), Is.EqualTo(InventoryCommandResult.Applied));
            Assert.That(Find("third").hero, Is.EqualTo(HeroClass.None));
            Assert.That(inventory.Snapshot().Items.Count, Is.EqualTo(3));
        }

        [Test]
        public void BulkSaleSkipsFavoritesAndEquippedItems()
        {
            Grant("favorite");
            Grant("grid");
            Grant("equipped");
            Grant("individual");
            inventory.SetFavorite(Revision, "favorite", true);
            inventory.SetFavorite(Revision, "individual", true);
            inventory.Equip(Revision, "equipped", HeroClass.Knight, 0);
            long stale = Revision;
            Assert.That(inventory.SellAll(stale), Is.EqualTo(1));
            Assert.That(inventory.SellAll(stale), Is.Zero);
            Assert.That(essence, Is.EqualTo(new BigInteger(10)));
            inventory.SetFavorite(Revision, "favorite", false);
            Assert.That(inventory.SellAll(Revision), Is.EqualTo(1));
            Assert.That(inventory.Sell(Revision, "individual"), Is.EqualTo(InventoryCommandResult.Applied));
            Assert.That(inventory.Sell(Revision, "equipped"), Is.EqualTo(InventoryCommandResult.Applied));
            Assert.That(inventory.Sell(Revision, "equipped"), Is.EqualTo(InventoryCommandResult.Rejected));
            Assert.That(inventory.Grant(Item("equipped")), Is.False);
            Assert.That(essence, Is.EqualTo(new BigInteger(40)));
        }

        [Test]
        public void DeferredReplacementWaitsForAllEffects()
        {
            Grant("worn");
            Grant("replacement");
            inventory.Equip(Revision, "worn", HeroClass.Knight, 0);
            IDisposable first = inventory.BeginEffect("worn", HeroClass.Knight);
            IDisposable last = inventory.BeginEffect("worn", HeroClass.Knight);
            Assert.That(inventory.Equip(Revision, "replacement", HeroClass.Knight, 0, "worn"),
                Is.EqualTo(InventoryCommandResult.Deferred));
            Assert.That(inventory.Equip(Revision, "replacement", HeroClass.Knight, 0, "worn"),
                Is.EqualTo(InventoryCommandResult.Rejected));
            Assert.That(inventory.Snapshot().PendingItemIds, Is.EquivalentTo(new[] { "worn", "replacement" }));
            Assert.That(inventory.SellAll(Revision), Is.Zero);
            first.Dispose();
            Assert.That(Find("worn").hero, Is.EqualTo(HeroClass.Knight));
            last.Dispose();
            Assert.That(Find("worn").hero, Is.EqualTo(HeroClass.None));
            Assert.That(Find("replacement").hero, Is.EqualTo(HeroClass.Knight));
        }

        [Test]
        public void EndingAnEffectPaysForDeferredSaleOnce()
        {
            Grant("worn");
            inventory.Equip(Revision, "worn", HeroClass.Knight, 0);
            IDisposable effect = inventory.BeginEffect("worn", HeroClass.Knight);
            Assert.That(inventory.Sell(Revision, "worn"), Is.EqualTo(InventoryCommandResult.Deferred));
            Assert.That(inventory.Sell(Revision, "worn"), Is.EqualTo(InventoryCommandResult.Rejected));
            Assert.That(essence, Is.EqualTo(BigInteger.Zero));
            effect.Dispose();
            effect.Dispose();
            Assert.That(essence, Is.EqualTo(new BigInteger(10)));
            Assert.That(inventory.Snapshot().Items, Is.Empty);
        }

        [TestCase("sale", HeroClass.Knight)]
        [TestCase("unequip", HeroClass.Knight)]
        [TestCase("replacement", HeroClass.Knight)]
        [TestCase("transfer", HeroClass.Knight)]
        [TestCase("transfer", HeroClass.Cleric)]
        public void DeathCancelsPendingActionsBeforeEffectTeardown(string action, HeroClass dead)
        {
            Grant("worn");
            Grant("replacement");
            inventory.Equip(Revision, "worn", HeroClass.Knight, 0);
            IDisposable effect = inventory.BeginEffect("worn", HeroClass.Knight);
            var result = action switch
            {
                "sale" => inventory.Sell(Revision, "worn"),
                "unequip" => inventory.Unequip(Revision, "worn"),
                "replacement" => inventory.Equip(Revision, "replacement", HeroClass.Knight, 0, "worn"),
                _ => inventory.Equip(Revision, "worn", HeroClass.Cleric, 0)
            };
            Assert.That(result, Is.EqualTo(InventoryCommandResult.Deferred));
            party.Remove(dead);
            inventory.HeroDied(dead);
            effect.Dispose();
            Assert.That(Find("worn").hero, Is.EqualTo(HeroClass.Knight));
            Assert.That(Find("replacement").hero, Is.EqualTo(HeroClass.None));
            Assert.That(inventory.Snapshot().PendingItemIds, Is.Empty);
            Assert.That(essence, Is.EqualTo(BigInteger.Zero));
        }

        [Test]
        public void SaveRoundTripRetainsGearForAbsentHeroAndBlocksSoldItemReplay()
        {
            Grant("worn");
            Grant("sold");
            inventory.SetFavorite(Revision, "worn", true);
            inventory.Equip(Revision, "worn", HeroClass.Knight, 1);
            inventory.Sell(Revision, "sold");
            party.Remove(HeroClass.Knight);
            inventory.RosterChanged();
            InventorySave saved = JsonUtility.FromJson<InventorySave>(JsonUtility.ToJson(inventory.Capture()));
            inventory.Restore(saved);
            Assert.That(inventory.Grant(Item("sold")), Is.False);
            Assert.That(Find("worn").hero, Is.EqualTo(HeroClass.Knight));
            party.Add(HeroClass.Knight);
            party.Reverse();
            inventory.RosterChanged();
            Assert.That(Find("worn").slot, Is.EqualTo(1));
            Assert.That(Find("worn").favorite, Is.True);
            inventory.Restore(null);
            Assert.That(inventory.Snapshot().Items, Is.Empty);
        }

        [Test]
        public void ProgressionFileMigratesBothModesAndTarotAndCanBeCopied()
        {
            string path = System.IO.Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".json");
            string copiedPath = path + ".copy";
            try
            {
                var legacyCampaign = new CampaignRunSave
                {
                    version = CampaignRunSave.CurrentVersion,
                    progression = new CampaignSaveDto(),
                    heroes = new[] { new HeroSave { heroClass = HeroClass.Knight, level = 1 } },
                    essence = "12",
                    essenceEarned = "12"
                };
                var legacyTarot = new TarotCollectionSave
                {
                    version = TarotCollectionSave.CurrentVersion,
                    cards = new[]
                    {
                        new TarotCardProgress
                        {
                            cardId = "TSO-00-TheFool",
                            rank = 1,
                            counters = Array.Empty<TarotMilestoneCounter>()
                        }
                    }
                };
                var file = new PlayerSaveFile(path, key => key switch
                {
                    PlayerSaveFile.LegacyAdventureKey => JsonUtility.ToJson(legacyCampaign),
                    PlayerSaveFile.LegacyChaosKey => JsonUtility.ToJson(legacyCampaign),
                    PlayerSaveFile.LegacyTarotKey => JsonUtility.ToJson(legacyTarot),
                    _ => null
                });

                Assert.That(file.TryRead(out var migrated), Is.True);
                Assert.That(migrated.adventure[0].essence, Is.EqualTo("12"));
                Assert.That(migrated.chaos[0].essence, Is.EqualTo("12"));
                Assert.That(migrated.tarot[0].cards[0].rank, Is.EqualTo(1));
                Assert.That(System.IO.File.Exists(path), Is.True);

                legacyCampaign.essence = "35";
                Assert.That(new CampaignCheckpoint(file, chaos: true).Save(legacyCampaign), Is.True);
                System.IO.File.Copy(path, copiedPath);

                Assert.That(new PlayerSaveFile(copiedPath).TryRead(out var copied), Is.True);
                Assert.That(copied.adventure[0].essence, Is.EqualTo("12"));
                Assert.That(copied.chaos[0].essence, Is.EqualTo("35"));
                Assert.That(copied.tarot[0].cards[0].rank, Is.EqualTo(1));
            }
            finally
            {
                System.IO.File.Delete(path);
                System.IO.File.Delete(copiedPath);
            }
        }

        [Test]
        public void CheckpointReadsOlderSavesAndDeletesQueuedRewardsWithTheCampaign()
        {
            string key = System.IO.Path.Combine(Application.temporaryCachePath, "tests.inventory-checkpoint." + Guid.NewGuid() + ".json");
            try
            {
                var checkpoint = new CampaignCheckpoint(key);
                var old = new CampaignRunSave
                {
                    version = CampaignRunSave.CurrentVersion,
                    progression = new CampaignSaveDto(),
                    heroes = new[] { new HeroSave { heroClass = HeroClass.Knight, attributes = new Attributes(), level = 1 } },
                    essence = "0",
                    essenceEarned = "0"
                };
                Assert.That(checkpoint.Save(old), Is.True);
                Assert.That(checkpoint.TryRead(out var saved, out _, out _), Is.True);
                inventory.Restore(saved.inventory);
                Assert.That(inventory.Snapshot().Items, Is.Empty);
                Assert.That(saved.waveRewards?.earned, Is.Null.Or.Empty);

                var unique = Item("earned");
                unique.rarity = ItemRarity.Unique;
                saved.waveRewards = new WaveRewardSave
                {
                    earned = new[] { unique },
                    uniqueOccurrences = new[] { "fixture:cycle0" }
                };
                Assert.That(checkpoint.Save(saved), Is.True);
                Assert.That(checkpoint.TryRead(out var restored, out _, out _), Is.True);
                Assert.That(restored.waveRewards.earned.Single().instanceId, Is.EqualTo("earned"));
                Assert.That(restored.waveRewards.uniqueOccurrences, Does.Contain("fixture:cycle0"));

                System.IO.File.Delete(key);
                Assert.That(checkpoint.TryRead(out _, out _, out _), Is.False);
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        [Test]
        public void FavoriteWithMissingContentSurvivesRepeatedLoadsAndBulkSelling()
        {
            var item = Item("favorite");
            item.itemTypeId = "removed-template";
            item.iconId = "removed-icon";
            item.effects.Add(new RolledItemEffect { effectId = "removed-affix", cooldownSeconds = 6 });
            Assert.That(inventory.Grant(item), Is.True);
            Grant("ordinary");
            Assert.That(inventory.SetFavorite(Revision, "favorite", true), Is.True);
            var saved = JsonUtility.FromJson<InventorySave>(JsonUtility.ToJson(inventory.Capture()));

            inventory.Restore(saved);
            inventory.Restore(saved);
            Assert.That(inventory.SellAll(Revision), Is.EqualTo(1));
            Assert.That(essence, Is.EqualTo(new BigInteger(10)));
            OwnedItem favorite = inventory.Snapshot().Items.Single();
            Assert.That(favorite.favorite, Is.True);
            Assert.That(favorite.item.itemTypeId, Is.EqualTo("removed-template"));
            Assert.That(favorite.item.iconId, Is.EqualTo("removed-icon"));
            Assert.That(favorite.item.effects.Single().cooldownSeconds, Is.EqualTo(6));
            Assert.That(favorite.item.essenceSaleValue, Is.EqualTo(10));
        }

        [Test]
        public void FailedInventoryCheckpointLeavesOwnershipAndEssenceUntouched()
        {
            bool writable = true;
            inventory = new CampaignInventory(party.Contains, amount => essence += amount, () => running,
                (_, _) => writable);
            Grant("owned");
            long revision = Revision;
            writable = false;
            Assert.That(inventory.SetFavorite(revision, "owned", true), Is.False);
            Assert.That(inventory.Equip(revision, "owned", HeroClass.Knight, 0), Is.EqualTo(InventoryCommandResult.Rejected));
            Assert.That(inventory.Sell(revision, "owned"), Is.EqualTo(InventoryCommandResult.Rejected));
            Assert.That(inventory.SellAll(revision), Is.Zero);
            Assert.That(Find("owned").favorite, Is.False);
            Assert.That(Find("owned").hero, Is.EqualTo(HeroClass.None));
            Assert.That(essence, Is.EqualTo(BigInteger.Zero));
            Assert.That(Revision, Is.EqualTo(revision));
            writable = true;
            Assert.That(inventory.Sell(revision, "owned"), Is.EqualTo(InventoryCommandResult.Applied));
            Assert.That(essence, Is.EqualTo(new BigInteger(10)));
        }

        [Test]
        public void StaleCampaignReferenceCannotPayFromStoppedCampaign()
        {
            Grant("worn");
            inventory.Equip(Revision, "worn", HeroClass.Knight, 0);
            IDisposable effect = inventory.BeginEffect("worn", HeroClass.Knight);
            Assert.That(inventory.Sell(Revision, "worn"), Is.EqualTo(InventoryCommandResult.Deferred));
            running = false;
            effect.Dispose();
            Assert.That(inventory.Sell(Revision, "worn"), Is.EqualTo(InventoryCommandResult.Rejected));
            Assert.That(inventory.Grant(Item("other")), Is.False);
            Assert.That(essence, Is.EqualTo(BigInteger.Zero));
        }

        [Test]
        public void GrantAndSnapshotDoNotExposeInventoryStateToMutation()
        {
            RolledItem item = Item("original");
            Assert.That(inventory.Grant(item), Is.True);
            item.essenceSaleValue = 999;
            OwnedItem snapshot = Find("original");
            snapshot.item.essenceSaleValue = 1000;
            snapshot.hero = HeroClass.Cleric;
            Assert.That(Find("original").hero, Is.EqualTo(HeroClass.None));
            Assert.That(Find("original").item.essenceSaleValue, Is.EqualTo(10));
        }

        void Grant(string id) => Assert.That(inventory.Grant(Item(id)), Is.True);

        OwnedItem Find(string id) => inventory.Snapshot().Items.Single(item => item.item.instanceId == id);

        static RolledItem Item(string id) => new RolledItem { instanceId = id, essenceSaleValue = 10 };
    }
}
