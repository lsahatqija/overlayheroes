using System.Collections.Generic;
using NUnit.Framework;
using OverlayHeroes.Combat;
using OverlayHeroes.Dialogue;
using OverlayHeroes.Loadouts;
using OverlayHeroes.Runtime;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class Phase6LoadoutDialogueTests
    {
        [Test]
        public void TarotLoadoutSavesEachChangeAndRestoresExactSlots()
        {
            string path = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath, System.Guid.NewGuid() + ".json");
            var file = new PlayerSaveFile(path);
            var fool = UnityEngine.Resources.Load<TarotCard>("TarotCards/TSO-00-TheFool");
            var death = UnityEngine.Resources.Load<TarotCard>("TarotCards/TSO-13-Death");
            var catalog = new[] { fool, death };
            try
            {
                System.IO.File.WriteAllText(path, "{\"version\":1,\"adventure\":[],\"chaos\":[],\"tarot\":[]}");
                var loadout = new SavedTarotLoadout(file);
                loadout.Restore(catalog);
                Assert.That(loadout.GetCard(0), Is.Null);
                Assert.That(loadout.TryEquip(fool), Is.False);

                var definition = fool.CreateDefinition();
                var store = new TarotCollectionStore(path);
                Assert.That(store.TryLoad(out var collection), Is.True);
                TarotCollectionStore.ApplyWaveClear(collection, definition, 100);
                var progress = TarotCollectionStore.FindCard(collection, fool.cardId);
                Assert.That(progress.rank, Is.EqualTo(1));
                Assert.That(TarotCollectionStore.GetCount(progress, TarotMilestoneMetric.Dodges), Is.Zero);
                Assert.That(store.TrySave(collection), Is.True);
                Assert.That(loadout.TryEquip(fool), Is.True);
                var hero = new ModifierSet();
                loadout.Effects.AddHero(hero);
                Assert.That(hero.Evaluate(CombatStat.DodgeChance, 0f), Is.EqualTo(.02f).Within(.0001f));
                Assert.That(file.TryRead(out var saved), Is.True);
                Assert.That(saved.tarotLoadout, Is.EqualTo(new[] { fool.cardId, "", "", "" }));

                TarotCollectionStore.ApplyWaveClear(collection, definition, 59);
                Assert.That(progress.rank, Is.EqualTo(1));
                TarotCollectionStore.ApplyWaveClear(collection, definition, 1);
                Assert.That(progress.rank, Is.EqualTo(2));
                Assert.That(store.TrySave(collection), Is.True);
                loadout.RefreshProgress(new[] { (definition, 1, progress.rank) });
                Assert.That(hero.Evaluate(CombatStat.DodgeChance, 0f), Is.EqualTo(.03f).Within(.0001f));

                var restarted = new SavedTarotLoadout(new PlayerSaveFile(path));
                restarted.Restore(catalog);
                Assert.That(restarted.GetCard(0), Is.SameAs(fool));
                Assert.That(restarted.Effects.Get(0).Effect.Modifiers[0].Value, Is.EqualTo(.03f).Within(.0001f));

                Assert.That(loadout.TryEquip(death), Is.False);
                var taggedKills = new Dictionary<EnemyTags, long> { { EnemyTags.Undead, 10 } };
                var wave = new TarotWaveClear(System.Guid.NewGuid(), 0, taggedKills);
                Assert.That(file.TryUpdate(profile => TarotCollectionStore.SettleWaveClears(profile,
                    new CampaignRunSave(), new[] { death.CreateDefinition() }, new List<TarotWaveClear> { wave },
                    new List<(TarotDefinition, int, int)>())), Is.True);
                Assert.That(loadout.TryEquip(death), Is.True);
                Assert.That(loadout.TryEquip(death), Is.False);
                Assert.That(loadout.TryUnequip(0), Is.True);

                var restored = new SavedTarotLoadout(new PlayerSaveFile(path));
                restored.Restore(catalog);
                Assert.That(restored.GetCard(0), Is.Null);
                Assert.That(restored.GetCard(1), Is.SameAs(death));
                Assert.That(restored.Effects.Get(1).Id, Is.EqualTo(death.cardId));

                Assert.That(restored.TryUnequip(1), Is.True);
                loadout.Restore(catalog);
                Assert.That(loadout.GetCard(1), Is.Null);
                Assert.That(loadout.Effects.Get(1), Is.Null);
            }
            finally
            {
                System.IO.File.Delete(path);
            }
        }

        [Test]
        public void DeathAssetUsesUndeadKillsForUnlockAndEveryUpgrade()
        {
            var death = UnityEngine.Resources.Load<TarotCard>("TarotCards/TSO-13-Death").CreateDefinition();
            Assert.That(death.Unlock.Metric, Is.EqualTo(TarotMilestoneMetric.TaggedEnemyKills));
            Assert.That(death.Unlock.EnemyTag, Is.EqualTo(EnemyTags.Undead));
            Assert.That(death.Unlock.Count, Is.EqualTo(10));

            int[] thresholds = { 20, 50, 100, 175, 300 };
            for (int rank = 2; rank <= death.RankCount; rank++)
            {
                TarotMilestone milestone = death.GetRank(rank).Milestone;
                Assert.That(milestone.Metric, Is.EqualTo(TarotMilestoneMetric.TaggedEnemyKills));
                Assert.That(milestone.EnemyTag, Is.EqualTo(EnemyTags.Undead));
                Assert.That(milestone.Count, Is.EqualTo(thresholds[rank - 2]));
            }
        }

        [Test]
        public void DeathSettlesTaggedKillsOnceAlongsideFoolAndStartsRankingOnFollowingWave()
        {
            var death = UnityEngine.Resources.Load<TarotCard>("TarotCards/TSO-13-Death").CreateDefinition();
            var fool = UnityEngine.Resources.Load<TarotCard>("TarotCards/TSO-00-TheFool").CreateDefinition();
            var profile = new PlayerSave();
            var run = new CampaignRunSave();
            var cards = new[] { fool, death };
            var kills = new Dictionary<EnemyTags, long>();
            for (int index = 0; index < 10; index++)
                TarotWaveClear.RecordTags(kills, new[] { EnemyTags.Undead, EnemyTags.Knight, EnemyTags.Undead });
            TarotWaveClear.RecordTags(kills, new[] { EnemyTags.Knight, EnemyTags.Humanoid });

            var clears = new List<TarotWaveClear> { new TarotWaveClear(System.Guid.NewGuid(), 0, kills) };
            void Settle() => TarotCollectionStore.SettleWaveClears(profile, run, cards, clears,
                new List<(TarotDefinition, int, int)>());

            Settle();
            var collection = TarotCollectionStore.GetCollection(profile);
            var progress = TarotCollectionStore.FindCard(collection, death.Id);
            var upgrade = death.GetRank(2).Milestone;
            Assert.That(TarotCollectionStore.FindCard(collection, fool.Id).rank, Is.EqualTo(1));
            Assert.That(progress.rank, Is.EqualTo(1));
            Assert.That(TarotCollectionStore.GetCount(progress, death.Unlock, unlocking: true), Is.EqualTo(10));
            Assert.That(TarotCollectionStore.GetCount(progress, upgrade), Is.Zero);

            Settle();
            Assert.That(TarotCollectionStore.GetCount(progress, upgrade), Is.Zero);
            clears.Add(new TarotWaveClear(System.Guid.NewGuid(), 60,
                new Dictionary<EnemyTags, long> { { EnemyTags.Undead, 20 } }));
            clears.Add(clears[0]);
            clears.Add(clears[1]);
            Settle();
            Assert.That(progress.rank, Is.EqualTo(2));
            Assert.That(TarotCollectionStore.FindCard(collection, fool.Id).rank, Is.EqualTo(2));
            Assert.That(TarotCollectionStore.GetCount(progress, upgrade), Is.EqualTo(20));
        }

        [TestCase(TarotMilestoneMetric.WaveClears, 0f, 1)]
        [TestCase(TarotMilestoneMetric.Dodges, 0f, 4)]
        [TestCase(TarotMilestoneMetric.TypedHits, 0f, 2)]
        [TestCase(TarotMilestoneMetric.AllStartingHeroesAboveHealth, .75f, 0)]
        [TestCase(TarotMilestoneMetric.AllStartingHeroesAboveHealth, .70f, 1)]
        [TestCase(TarotMilestoneMetric.SurvivorBelowHealth, .25f, 0)]
        [TestCase(TarotMilestoneMetric.SurvivorBelowHealth, .50f, 1)]
        [TestCase(TarotMilestoneMetric.DeathlessWaveClears, 0f, 1)]
        [TestCase(TarotMilestoneMetric.WaveClearsWithMinimumSurvivors, 2f, 1)]
        [TestCase(TarotMilestoneMetric.WaveClearsWithExactSurvivors, 1f, 0)]
        [TestCase(TarotMilestoneMetric.WaveClearsWithExactSurvivors, 2f, 1)]
        [TestCase(TarotMilestoneMetric.WaveClearsWithinTime, 30f, 1)]
        [TestCase(TarotMilestoneMetric.WaveClearsWithinTime, 29f, 0)]
        [TestCase(TarotMilestoneMetric.EnemyPhysicalHitsSurvived, 0f, 3)]
        [TestCase(TarotMilestoneMetric.CriticalHits, 0f, 1)]
        [TestCase(TarotMilestoneMetric.WaveClearsWithEnemyCritical, 0f, 1)]
        [TestCase(TarotMilestoneMetric.DeathlessWaveClearsWithLowHealth, .50f, 1)]
        [TestCase(TarotMilestoneMetric.TaggedEnemyKills, 0f, 1)]
        [TestCase(TarotMilestoneMetric.WaveClearsAtLeastTime, 30f, 1)]
        [TestCase(TarotMilestoneMetric.WaveClearsAtLeastTime, 40f, 0)]
        [TestCase(TarotMilestoneMetric.EffectiveAllyHealsReceived, 0f, 2)]
        [TestCase(TarotMilestoneMetric.WaveClearsWithHarmfulStatusTypes, 2f, 1)]
        [TestCase(TarotMilestoneMetric.WaveClearsWithHarmfulStatusTypes, 3f, 0)]
        [TestCase(TarotMilestoneMetric.EnemyKills, 0f, 2)]
        public void TarotWaveCreditsOnlyMatchingMilestones(TarotMilestoneMetric metric, float threshold, long expected)
        {
            var wave = new TarotWaveClear(System.Guid.NewGuid(), 4, null)
            {
                CombatSeconds = 30,
                Survivors = 2,
                AllStartingHeroesSurvived = true,
                LowestStartingHeroHealth = .75f,
                LowestSurvivorHealth = .25f,
                PhysicalHitsSurvived = 3,
                EnemyCriticalHit = true,
                EffectiveAllyHeals = 2
            };
            wave.RecordHeroHit(DamageType.Arcane, true);
            wave.RecordHeroHit(DamageType.Arcane, false);
            wave.RecordHeroHit(DamageType.Holy, false);
            wave.RecordEnemyDefeat(new[] { EnemyTags.Demon, EnemyTags.Demon, EnemyTags.Horror });
            wave.RecordEnemyDefeat(new[] { EnemyTags.Beast });
            wave.HarmfulStatuses.Add(StatusEffectType.Poison);
            wave.HarmfulStatuses.Add(StatusEffectType.Poison);
            wave.HarmfulStatuses.Add(StatusEffectType.Freeze);

            var milestone = new TarotMilestone(metric, 1, threshold,
                metric == TarotMilestoneMetric.TaggedEnemyKills ? EnemyTags.Demon : (EnemyTags?)null,
                metric == TarotMilestoneMetric.TypedHits ? DamageType.Arcane : (DamageType?)null);
            Assert.That(wave.GetCredit(milestone), Is.EqualTo(expected));
        }

        [Test]
        public void TarotHeroUnlocksUseCommittedDistinctClassesAndHighestLevel()
        {
            var profile = new PlayerSave();
            var run = new CampaignRunSave();
            TarotDefinition emperor = MilestoneCard("emperor", TarotMilestoneMetric.HeroLevelReached, 10);
            TarotDefinition lovers = MilestoneCard("lovers", TarotMilestoneMetric.DistinctHeroesRecruited, 2);
            var cards = new[] { emperor, lovers };
            void Commit(int level, params HeroClass[] recruited) =>
                TarotCollectionStore.SettleWaveClears(profile, run, cards, new List<TarotWaveClear>(),
                    new List<(TarotDefinition, int, int)>(), recruited, level);

            Commit(9, HeroClass.Knight, HeroClass.Knight);
            Commit(8, HeroClass.Knight);
            var collection = TarotCollectionStore.GetCollection(profile);
            Assert.That(TarotCollectionStore.FindCard(collection, emperor.Id).rank, Is.Zero);
            Assert.That(TarotCollectionStore.FindCard(collection, lovers.Id).rank, Is.Zero);
            Assert.That(collection.highestHeroLevel, Is.EqualTo(9));
            Assert.That(collection.recruitedHeroes, Is.EqualTo(new[] { HeroClass.Knight }));
            Commit(10, HeroClass.Battlebard);
            Assert.That(TarotCollectionStore.FindCard(collection, emperor.Id).rank, Is.EqualTo(1));
            Assert.That(TarotCollectionStore.FindCard(collection, lovers.Id).rank, Is.EqualTo(1));
        }

        private static TarotDefinition MilestoneCard(string id, TarotMilestoneMetric unlock, int count)
        {
            var effect = new EffectDefinition(id, id, EffectActivation.Passive, null);
            var ranks = new TarotRankDefinition[TarotDefinition.MaxRank];
            ranks[0] = new TarotRankDefinition(effect);
            for (int index = 1; index < ranks.Length; index++)
                ranks[index] = new TarotRankDefinition(effect, new TarotMilestone(TarotMilestoneMetric.WaveClears, index));
            return new TarotDefinition(new TarotMilestone(unlock, count), ranks);
        }

        [Test]
        public void DeathReducesDamageFromSurvivingAndNewEnemiesUntilRemovalOrWaveEnd()
        {
            var death = UnityEngine.Resources.Load<TarotCard>("TarotCards/TSO-13-Death").CreateDefinition();
            using var loadout = new PartyTarotLoadout(4);
            var stats = new CombatStats { MaximumHealth = 2000f };
            var hero = new CombatantState("hero", CombatFaction.Heroes, stats, 2000f, 0f);
            var survivor = new CombatantState("survivor", CombatFaction.Enemies, stats, 2000f, 0f);
            var reinforcement = new CombatantState("reinforcement", CombatFaction.Enemies, stats, 2000f, 0f);
            var resolver = new CombatResolver(new SeededRandomSource(42), new ManualCombatClock());
            float Hit(CombatantState source, CombatantState target, DamageType type) =>
                resolver.Damage(new DamageRequest(source, target, 100f, 0f, 1f, type, canBeDodged: false)).Amount;

            loadout.AddHero(hero.Modifiers);
            loadout.AddEnemy(survivor);
            loadout.Equip(0, death.AtRank(6));
            loadout.BeginEncounter();
            Assert.That(Hit(survivor, hero, DamageType.Physical), Is.EqualTo(100f));

            loadout.OnEnemyDefeated();
            loadout.OnEnemyDefeated();
            loadout.AddEnemy(reinforcement);
            Assert.That(Hit(survivor, hero, DamageType.Physical), Is.EqualTo(85f));
            Assert.That(Hit(reinforcement, hero, DamageType.Arcane), Is.EqualTo(85f));
            Assert.That(Hit(hero, survivor, DamageType.Holy), Is.EqualTo(100f));

            loadout.RemoveEnemy(reinforcement.Modifiers);
            Assert.That(Hit(reinforcement, hero, DamageType.Arcane), Is.EqualTo(100f));
            loadout.Unequip(0);
            Assert.That(Hit(survivor, hero, DamageType.Physical), Is.EqualTo(100f));
            loadout.Equip(0, death.AtRank(1));
            loadout.OnEnemyDefeated();
            Assert.That(Hit(survivor, hero, DamageType.Physical), Is.EqualTo(100f));

            loadout.EndEncounter();
            loadout.BeginEncounter();
            loadout.OnEnemyDefeated();
            Assert.That(Hit(survivor, hero, DamageType.Physical), Is.EqualTo(96f));
            loadout.EndEncounter();
            Assert.That(Hit(survivor, hero, DamageType.Physical), Is.EqualTo(100f));
        }

        [Test]
        public void TarotDamageEffectsCombineByTypeAndLiveHealthWhileFixedClicksBypassThem()
        {
            using var loadout = new PartyTarotLoadout(4);
            var stats = new CombatStats { MaximumHealth = 1000f };
            var hero = new CombatantState("hero", CombatFaction.Heroes, stats);
            var enemy = new CombatantState("enemy", CombatFaction.Enemies, stats);
            var resolver = new CombatResolver(new SeededRandomSource(3), new ManualCombatClock());
            float Hit(CombatantState source, CombatantState target, DamageType type, bool fixedAmount = false) =>
                resolver.Damage(new DamageRequest(source, target, 100f, 0f, 1f, type, false, fixedAmount)).Amount;
            void SetHealth(float health) => enemy.UpdateBaseStatsAndResources(stats, health, 0f);

            loadout.AddHero(hero);
            loadout.AddEnemy(enemy);
            loadout.Equip(0, CombatCard("magician", TarotTarget.EnemyParty, TarotEffectTrigger.Always,
                TarotEffectKind.DamageTakenMultiplier, 1.2f, damageType: DamageType.Arcane));
            loadout.Equip(1, CombatCard("tower", TarotTarget.EnemyParty, TarotEffectTrigger.TargetHealthBelow,
                TarotEffectKind.DamageTakenMultiplier, 1.2f, .35f));
            loadout.Equip(2, CombatCard("priestess", TarotTarget.EnemyParty, TarotEffectTrigger.TargetHealthAbove,
                TarotEffectKind.DamageDealtMultiplier, .8f, .75f));
            loadout.Equip(3, CombatCard("strength", TarotTarget.HeroParty, TarotEffectTrigger.Always,
                TarotEffectKind.DamageTakenMultiplier, .9f, damageType: DamageType.Physical));
            loadout.BeginEncounter();

            Assert.That(Hit(enemy, hero, DamageType.Physical), Is.EqualTo(72f).Within(.001f));
            Assert.That(Hit(enemy, hero, DamageType.Holy), Is.EqualTo(80f).Within(.001f));
            SetHealth(750f);
            Assert.That(Hit(enemy, hero, DamageType.Physical), Is.EqualTo(90f).Within(.001f));
            SetHealth(350f);
            Assert.That(Hit(hero, enemy, DamageType.Arcane), Is.EqualTo(120f).Within(.001f));
            SetHealth(349f);
            Assert.That(Hit(hero, enemy, DamageType.Arcane), Is.EqualTo(144f).Within(.001f));
            SetHealth(349f);
            Assert.That(Hit(hero, enemy, DamageType.Holy), Is.EqualTo(120f).Within(.001f));
            SetHealth(349f);
            Assert.That(Hit(null, enemy, DamageType.Arcane, fixedAmount: true), Is.EqualTo(100f).Within(.001f));
        }

        [Test]
        public void TarotRosterAndEnemyTimeConditionsStayCurrentThroughMidWaveSwaps()
        {
            using var loadout = new PartyTarotLoadout(2);
            var stats = new CombatStats { MaximumHealth = 1000f, AttackDamage = 100f };
            var hero = new CombatantState("hero", CombatFaction.Heroes, stats);
            var ally = new CombatantState("ally", CombatFaction.Heroes, stats);
            var enemy = new CombatantState("enemy", CombatFaction.Enemies, stats);
            var lateEnemy = new CombatantState("late", CombatFaction.Enemies, stats);
            var resolver = new CombatResolver(new SeededRandomSource(3), new ManualCombatClock());
            float Hit(CombatantState target) => resolver.Damage(
                new DamageRequest(hero, target, 100f, 0f, 1f, DamageType.Physical, false)).Amount;

            var lovers = CombatCard("lovers", TarotTarget.HeroParty, TarotEffectTrigger.MinimumLivingHeroes,
                threshold: 2f, modifiers: new[] { Multiply("lovers", CombatStat.AttackDamage, 1.14f) });
            var devil = CombatCard("devil", TarotTarget.EnemyParty, TarotEffectTrigger.EnemyCombatTime,
                TarotEffectKind.DamageTakenMultiplier, 1.18f, 20f);
            loadout.Equip(0, lovers);
            loadout.AddHero(hero);
            loadout.AddEnemy(enemy);
            loadout.BeginEncounter();
            Assert.That(hero.GetStat(CombatStat.AttackDamage), Is.EqualTo(100f));
            loadout.AddHero(ally);
            Assert.That(hero.GetStat(CombatStat.AttackDamage), Is.EqualTo(114f).Within(.001f));
            ally.Retire();
            Assert.That(hero.GetStat(CombatStat.AttackDamage), Is.EqualTo(100f));

            loadout.AdvanceEncounter(19d);
            loadout.AddEnemy(lateEnemy);
            loadout.Equip(1, devil);
            Assert.That(Hit(enemy), Is.EqualTo(100f));
            loadout.AdvanceEncounter(1d);
            Assert.That(Hit(enemy), Is.EqualTo(118f).Within(.001f));
            Assert.That(Hit(lateEnemy), Is.EqualTo(100f));
            loadout.Unequip(1);
            Assert.That(Hit(enemy), Is.EqualTo(100f));
            loadout.Equip(1, devil);
            Assert.That(Hit(enemy), Is.EqualTo(118f).Within(.001f));
            loadout.AdvanceEncounter(19d);
            Assert.That(Hit(lateEnemy), Is.EqualTo(118f).Within(.001f));
            loadout.EndEncounter();
            Assert.That(Hit(enemy), Is.EqualTo(100f));
            Assert.That(Hit(lateEnemy), Is.EqualTo(100f));
        }

        [Test]
        public void TarotWaveTriggersCapStacksAndDoNotReplayOnReequip()
        {
            using var loadout = new PartyTarotLoadout(4);
            var stats = new CombatStats { MaximumHealth = 100f, AttackDamage = 100f };
            var hero = new CombatantState("hero", CombatFaction.Heroes, stats, 95f);
            var enemy = new CombatantState("enemy", CombatFaction.Enemies, stats);
            var resolver = new CombatResolver(new SeededRandomSource(3), new ManualCombatClock());
            float HitHero() => resolver.Damage(
                new DamageRequest(enemy, hero, 10f, 0f, 1f, DamageType.Physical, false)).Amount;

            var sun = CombatCard("sun", TarotTarget.HeroParty, TarotEffectTrigger.EncounterStarted,
                TarotEffectKind.RestoreHealthFraction, .1f);
            var hangedMan = CombatCard("hanged", TarotTarget.HeroParty, TarotEffectTrigger.FirstHeroDeath,
                TarotEffectKind.DamageTakenMultiplier, .75f);
            var judgement = CombatCard("judgement", TarotTarget.HeroParty, TarotEffectTrigger.EachEnemyDeath,
                maxStacks: 4, modifiers: new[] { Multiply("judgement", CombatStat.AttackDamage, 1.05f) });
            var temperance = CombatCard("temperance", TarotTarget.HeroParty, TarotEffectTrigger.EncounterInterval,
                threshold: 30f, maxStacks: 4, modifiers: new[]
                {
                    Multiply("temperance", CombatStat.AttackDamage, 1.04f),
                    Multiply("temperance", CombatStat.HealingEfficiency, 1.04f)
                });

            loadout.AddHero(hero);
            loadout.Equip(0, sun);
            loadout.Equip(1, hangedMan);
            loadout.Equip(2, judgement);
            loadout.Equip(3, temperance);
            loadout.BeginEncounter();
            Assert.That(hero.Health, Is.EqualTo(100f));

            loadout.OnHeroDefeated();
            Assert.That(HitHero(), Is.EqualTo(7.5f).Within(.001f));
            loadout.Unequip(1);
            loadout.Equip(1, hangedMan);
            loadout.OnHeroDefeated();
            Assert.That(HitHero(), Is.EqualTo(10f).Within(.001f));
            loadout.Unequip(0);
            loadout.Equip(0, sun);
            Assert.That(hero.Health, Is.EqualTo(82.5f).Within(.001f));

            for (int kill = 0; kill < 6; kill++) loadout.OnEnemyDefeated();
            Assert.That(hero.GetStat(CombatStat.AttackDamage), Is.EqualTo(120f).Within(.001f));
            loadout.AdvanceEncounter(29d);
            Assert.That(hero.GetStat(CombatStat.HealingEfficiency), Is.EqualTo(1f));
            loadout.AdvanceEncounter(1d);
            Assert.That(hero.GetStat(CombatStat.HealingEfficiency), Is.EqualTo(1.04f).Within(.001f));
            loadout.AdvanceEncounter(150d);
            Assert.That(hero.GetStat(CombatStat.AttackDamage), Is.EqualTo(139.2f).Within(.001f));
            Assert.That(hero.GetStat(CombatStat.HealingEfficiency), Is.EqualTo(1.16f).Within(.001f));

            loadout.Equip(2, judgement);
            loadout.OnEnemyDefeated();
            Assert.That(hero.GetStat(CombatStat.AttackDamage), Is.EqualTo(121.8f).Within(.001f));
            loadout.AdvanceEncounter(15d);
            loadout.Equip(3, temperance);
            Assert.That(hero.GetStat(CombatStat.HealingEfficiency), Is.EqualTo(1f));
            loadout.AdvanceEncounter(14d);
            Assert.That(hero.GetStat(CombatStat.HealingEfficiency), Is.EqualTo(1f));
            loadout.AdvanceEncounter(1d);
            Assert.That(hero.GetStat(CombatStat.HealingEfficiency), Is.EqualTo(1.04f).Within(.001f));

            loadout.EndEncounter();
            Assert.That(hero.GetStat(CombatStat.AttackDamage), Is.EqualTo(100f));
            Assert.That(hero.GetStat(CombatStat.HealingEfficiency), Is.EqualTo(1f));
            var newHero = new CombatantState("new", CombatFaction.Heroes, stats, 50f);
            loadout.BeginEncounter();
            loadout.AddHero(newHero);
            Assert.That(hero.Health, Is.EqualTo(92.5f).Within(.001f));
            Assert.That(newHero.Health, Is.EqualTo(50f));
        }

        private static CombatModifier Multiply(string id, CombatStat stat, float factor) =>
            new CombatModifier(id, stat, ModifierOperation.Multiply, factor, id, ModifierStackingPolicy.Stack);

        private static TarotDefinition CombatCard(string id, TarotTarget target, TarotEffectTrigger trigger,
            TarotEffectKind kind = TarotEffectKind.StatModifiers, float magnitude = 0f, float threshold = 0f,
            int maxStacks = 1, DamageType? damageType = null, CombatModifier[] modifiers = null)
        {
            var effect = new EffectDefinition(id, id, EffectActivation.Triggered, modifiers);
            var ranks = new TarotRankDefinition[TarotDefinition.MaxRank];
            for (int index = 0; index < ranks.Length; index++)
            {
                var milestone = index == 0 ? null : new TarotMilestone(TarotMilestoneMetric.WaveClears, index);
                ranks[index] = new TarotRankDefinition(effect, milestone, target, trigger, kind,
                    threshold, magnitude, maxStacks, damageType);
            }
            return new TarotDefinition(new TarotMilestone(TarotMilestoneMetric.WaveClears, 1), ranks).AtRank(1);
        }

        [Test]
        public void TarotCollectionStartsEmptyAndReloadsRanksAndCounters()
        {
            string key = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath, "overlayheroes.tests.tarot." + System.Guid.NewGuid() + ".json");
            try
            {
                var store = new TarotCollectionStore(key);
                Assert.That(store.TryLoad(out var collection), Is.True);
                Assert.That(collection.cards, Is.Empty);
                collection.cards = new[]
                {
                    new TarotCardProgress
                    {
                        cardId = "TSO-00-TheFool",
                        rank = 3,
                        counters = new[] { new TarotMilestoneCounter { milestoneId = "dodges", count = 24 } }
                    },
                    new TarotCardProgress
                    {
                        cardId = "TSO-13-Death",
                        rank = 0,
                        counters = new[] { new TarotMilestoneCounter { milestoneId = "undead", count = 7 } }
                    }
                };
                Assert.That(store.TrySave(collection), Is.True);

                Assert.That(new TarotCollectionStore(key).TryLoad(out var loaded), Is.True);
                Assert.That(loaded.cards, Has.Length.EqualTo(2));
                Assert.That(loaded.cards[0].cardId, Is.EqualTo("TSO-00-TheFool"));
                Assert.That(loaded.cards[0].rank, Is.EqualTo(3));
                Assert.That(loaded.cards[0].counters[0].milestoneId, Is.EqualTo("dodges"));
                Assert.That(loaded.cards[0].counters[0].count, Is.EqualTo(24));
                Assert.That(loaded.cards[1].rank, Is.Zero);
                Assert.That(loaded.cards[1].counters[0].count, Is.EqualTo(7));
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        [TestCase("not json")]
        [TestCase("{\"version\":99,\"cards\":[]}")]
        public void TarotCollectionProtectsUnreadableSaves(string savedJson)
        {
            string key = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath, "overlayheroes.tests.tarot." + System.Guid.NewGuid() + ".json");
            try
            {
                System.IO.File.WriteAllText(key, savedJson);
                var store = new TarotCollectionStore(key);
                Assert.That(store.TryLoad(out _), Is.False);
                Assert.That(store.TrySave(new TarotCollectionSave
                {
                    version = TarotCollectionSave.CurrentVersion,
                    cards = System.Array.Empty<TarotCardProgress>()
                }), Is.False);
                Assert.That(System.IO.File.ReadAllText(key), Is.EqualTo(savedJson));
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        [Test]
        public void TarotAssetsHaveExplicitUniqueIds()
        {
            TarotCard[] cards = UnityEngine.Resources.LoadAll<TarotCard>("TarotCards");
            Assert.That(cards, Has.Length.EqualTo(22));
            var definitions = new List<TarotDefinition>();
            foreach (TarotCard card in cards)
            {
                Assert.That(card.cardId, Is.Not.Null.And.Not.Empty, card.name);
                TarotDefinition definition = card.CreateDefinition();
                Assert.That(definition.Id, Is.EqualTo(card.name));
                Assert.That(definition.RankCount, Is.EqualTo(TarotDefinition.MaxRank), card.name);
                Assert.That(definition.Unlock, Is.Not.Null, card.name);
                definitions.Add(definition);
            }
            var catalog = new TarotCatalog(definitions);
            Assert.That(catalog.Definitions, Has.Count.EqualTo(cards.Length));
        }

        [Test]
        public void TarotDeckResolvesApprovedRanksAndConditions()
        {
            var hero = TarotTarget.HeroParty;
            var enemy = TarotTarget.EnemyParty;
            int[] shortWaves = { 9, 24, 45, 75, 120 };
            int[] partyWaves = { 20, 48, 100, 180, 300 };
            int[] longWaves = { 25, 60, 125, 225, 375 };
            int[] typedHits = { 120, 320, 720, 1400, 2600 };
            int[] taggedKills = { 20, 50, 100, 175, 300 };
            float[] damage = { 4, 6, 8, 10, 12, 15 };
            float[] chance = { 2, 3, 4, 5, 6, 8 };
            float[] speed = { 3, 5, 7, 9, 11, 14 };
            float[] regen = { 8, 12, 16, 20, 25, 30 };
            float[] healthDamage = { 6, 9, 12, 15, 18, 22 };
            float[] stacked = { 1, 1.5f, 2, 2.5f, 3, 4 };
            var multiply = ModifierOperation.Multiply;
            var add = ModifierOperation.Add;
            var incoming = TarotEffectKind.DamageTakenMultiplier;
            var outgoing = TarotEffectKind.DamageDealtMultiplier;

            TarotMilestone Waves(int count = 1) => new TarotMilestone(TarotMilestoneMetric.WaveClears, count);
            TarotMilestone Typed(DamageType type, int count) =>
                new TarotMilestone(TarotMilestoneMetric.TypedHits, count, damageType: type);
            TarotMilestone Kills(EnemyTags tag, int count = 1) =>
                new TarotMilestone(TarotMilestoneMetric.TaggedEnemyKills, count, enemyTag: tag);

            void CheckCondition(TarotMilestone actual, TarotMilestone expected, string label)
            {
                Assert.That(actual.Metric, Is.EqualTo(expected.Metric), label);
                Assert.That(actual.ConditionThreshold, Is.EqualTo(expected.ConditionThreshold), label);
                Assert.That(actual.EnemyTag, Is.EqualTo(expected.EnemyTag), label);
                Assert.That(actual.DamageType, Is.EqualTo(expected.DamageType), label);
            }

            void Check(string id, TarotMilestone unlock, TarotMilestone upgrade, int[] thresholds,
                float[] percentages, TarotTarget expectedTarget, TarotEffectTrigger trigger = TarotEffectTrigger.Always,
                TarotEffectKind kind = TarotEffectKind.StatModifiers, float condition = 0f, int stacks = 1,
                DamageType? damageType = null, CombatStat[] stats = null, ModifierOperation operation = ModifierOperation.Multiply,
                bool reduction = false)
            {
                TarotCard asset = UnityEngine.Resources.Load<TarotCard>("TarotCards/" + id);
                Assert.That(asset, Is.Not.Null, id);
                TarotDefinition card = asset.CreateDefinition();
                Assert.That(card.Id, Is.EqualTo(id));
                Assert.That(card.RankCount, Is.EqualTo(6), id);
                CheckCondition(card.Unlock, unlock, id);
                Assert.That(TarotPresentation.Requirement(card.Unlock), Is.Not.Empty, id);
                Assert.That(card.Unlock.Count, Is.EqualTo(unlock.Count), id);
                Assert.That(asset.cardDescription, Does.Contain(string.Join("/", System.Array.ConvertAll(percentages,
                    value => value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)))), id);

                for (int rank = 1; rank <= card.RankCount; rank++)
                {
                    TarotRankDefinition current = card.GetRank(rank);
                    string label = $"{id}, rank {rank}";
                    if (rank > 1)
                    {
                        CheckCondition(current.Milestone, upgrade, label);
                        Assert.That(TarotPresentation.Requirement(current.Milestone), Is.Not.Empty, label);
                        Assert.That(current.Milestone.Count, Is.EqualTo(thresholds[rank - 2]), label);
                    }
                    Assert.That(TarotPresentation.Effect(current), Is.Not.Empty, label);
                    Assert.That(current.Target, Is.EqualTo(expectedTarget), label);
                    Assert.That(current.Kind, Is.EqualTo(kind), label);
                    Assert.That(current.Trigger, Is.EqualTo(trigger), label);
                    Assert.That(current.TriggerThreshold, Is.EqualTo(condition), label);
                    Assert.That(current.MaxStacks, Is.EqualTo(stacks), label);
                    Assert.That(current.DamageType, Is.EqualTo(damageType), label);
                    float fraction = percentages[rank - 1] * (reduction ? -.01f : .01f);

                    if (kind == TarotEffectKind.StatModifiers)
                    {
                        Assert.That(current.Effect.Modifiers, Has.Count.EqualTo(stats.Length), label);
                        for (int modifier = 0; modifier < stats.Length; modifier++)
                        {
                            CombatModifier entry = current.Effect.Modifiers[modifier];
                            Assert.That(entry.Stat, Is.EqualTo(stats[modifier]), label);
                            Assert.That(entry.Operation, Is.EqualTo(operation), label);
                            float expected = operation == ModifierOperation.Add ? fraction : 1f + fraction;
                            Assert.That(entry.Value, Is.EqualTo(expected).Within(.0001f), label);
                        }
                    }
                    else
                    {
                        Assert.That(current.Effect.Modifiers, Is.Empty, label);
                        float expected = kind == TarotEffectKind.RestoreHealthFraction ? fraction : 1f + fraction;
                        Assert.That(current.Magnitude, Is.EqualTo(expected).Within(.0001f), label);
                    }
                }
            }

            Check("TSO-00-TheFool", Waves(), new TarotMilestone(TarotMilestoneMetric.Dodges, 1),
                new[] { 60, 160, 360, 720, 1400 }, chance, hero, stats: new[] { CombatStat.DodgeChance }, operation: add);
            Check("TSO-01-Magician", Typed(DamageType.Arcane, 10), Typed(DamageType.Arcane, 1),
                typedHits, damage, enemy, kind: incoming, damageType: DamageType.Arcane);
            var healthy = new TarotMilestone(TarotMilestoneMetric.AllStartingHeroesAboveHealth, 1, .75f);
            Check("TSO-02-HighPriestess", healthy, healthy, shortWaves, healthDamage, enemy,
                TarotEffectTrigger.TargetHealthAbove, outgoing, .75f, reduction: true);
            var wounded = new TarotMilestone(TarotMilestoneMetric.SurvivorBelowHealth, 1, .5f);
            Check("TSO-03-Empress", wounded, wounded, shortWaves, regen, hero, stats: new[] { CombatStat.HealthRegeneration });
            Check("TSO-04-Emperor", new TarotMilestone(TarotMilestoneMetric.HeroLevelReached, 10),
                new TarotMilestone(TarotMilestoneMetric.DeathlessWaveClears, 1), partyWaves,
                new[] { 4f, 6f, 8f, 10f, 13f, 16f }, hero, stats: new[] { CombatStat.MaximumHealth });
            Check("TSO-05-Hierophant", Typed(DamageType.Holy, 10), Typed(DamageType.Holy, 1),
                typedHits, damage, enemy, kind: incoming, damageType: DamageType.Holy);
            Check("TSO-06-Lovers", new TarotMilestone(TarotMilestoneMetric.DistinctHeroesRecruited, 2),
                new TarotMilestone(TarotMilestoneMetric.WaveClearsWithMinimumSurvivors, 1, 2f), partyWaves, speed,
                hero, TarotEffectTrigger.MinimumLivingHeroes, condition: 2f, stats: new[] { CombatStat.AttackDamage });
            var quick = new TarotMilestone(TarotMilestoneMetric.WaveClearsWithinTime, 1, 30f);
            Check("TSO-07-Chariot", quick, quick, shortWaves, speed, hero, stats: new[] { CombatStat.ActionSpeedMultiplier });
            Check("TSO-08-Strength", new TarotMilestone(TarotMilestoneMetric.EnemyPhysicalHitsSurvived, 50),
                new TarotMilestone(TarotMilestoneMetric.EnemyPhysicalHitsSurvived, 1),
                new[] { 400, 1000, 2000, 3600, 6000 }, damage, hero, kind: incoming, damageType: DamageType.Physical, reduction: true);
            var alone = new TarotMilestone(TarotMilestoneMetric.WaveClearsWithExactSurvivors, 1, 1f);
            Check("TSO-09-Hermit", alone, alone, new[] { 6, 15, 30, 54, 90 }, regen,
                hero, stats: new[] { CombatStat.StaminaRegeneration });
            Check("TSO-10-Wheel", new TarotMilestone(TarotMilestoneMetric.CriticalHits, 10),
                new TarotMilestone(TarotMilestoneMetric.CriticalHits, 1), new[] { 100, 240, 520, 1000, 1800 }, chance,
                hero, stats: new[] { CombatStat.CriticalChance }, operation: add);
            var enemyCrit = new TarotMilestone(TarotMilestoneMetric.WaveClearsWithEnemyCritical, 1);
            Check("TSO-11-Justice", enemyCrit, enemyCrit, new[] { 15, 36, 75, 135, 225 }, chance, enemy,
                stats: new[] { CombatStat.CriticalChance }, operation: add, reduction: true);
            Check("TSO-12-HangedMan", new TarotMilestone(TarotMilestoneMetric.DeathlessWaveClearsWithLowHealth, 1, .25f),
                Waves(), longWaves, new[] { 7f, 10f, 13f, 16f, 20f, 25f }, hero,
                TarotEffectTrigger.FirstHeroDeath, incoming, reduction: true);
            Check("TSO-13-Death", Kills(EnemyTags.Undead, 10), Kills(EnemyTags.Undead), taggedKills,
                damage, enemy, TarotEffectTrigger.FirstEnemyDeath, outgoing, reduction: true);
            var slow = new TarotMilestone(TarotMilestoneMetric.WaveClearsAtLeastTime, 1, 40f);
            Check("TSO-14-Temperance", slow, slow, shortWaves, stacked, hero, TarotEffectTrigger.EncounterInterval,
                condition: 30f, stacks: 4, stats: new[] { CombatStat.AttackDamage, CombatStat.HealingEfficiency });
            Check("TSO-15-Devil", Kills(EnemyTags.Demon, 10), Kills(EnemyTags.Demon), taggedKills,
                new[] { 5f, 7f, 9f, 11f, 14f, 18f }, enemy, TarotEffectTrigger.EnemyCombatTime, incoming, 20f);
            Check("TSO-16-Tower", Kills(EnemyTags.Horror, 3), Kills(EnemyTags.Horror), new[] { 6, 15, 30, 55, 90 },
                healthDamage, enemy, TarotEffectTrigger.TargetHealthBelow, incoming, .35f);
            Check("TSO-17-Star", new TarotMilestone(TarotMilestoneMetric.EffectiveAllyHealsReceived, 20),
                new TarotMilestone(TarotMilestoneMetric.EffectiveAllyHealsReceived, 1), new[] { 160, 400, 880, 1600, 2800 },
                new[] { 6f, 9f, 12f, 15f, 19f, 24f }, hero, stats: new[] { CombatStat.HealingEfficiency });
            var harmful = new TarotMilestone(TarotMilestoneMetric.WaveClearsWithHarmfulStatusTypes, 1, 2f);
            Check("TSO-18-Moon", harmful, harmful, shortWaves, speed, enemy,
                stats: new[] { CombatStat.ActionSpeedMultiplier }, reduction: true);
            Check("TSO-19-Sun", new TarotMilestone(TarotMilestoneMetric.ZonesCleared, 1), Waves(), longWaves,
                new[] { 3f, 4f, 5f, 6f, 8f, 10f }, hero, TarotEffectTrigger.EncounterStarted, TarotEffectKind.RestoreHealthFraction);
            Check("TSO-20-Judgement", new TarotMilestone(TarotMilestoneMetric.EnemyKills, 50),
                new TarotMilestone(TarotMilestoneMetric.EnemyKills, 1), new[] { 75, 175, 350, 650, 1000 },
                stacked, hero, TarotEffectTrigger.EachEnemyDeath, stacks: 4, stats: new[] { CombatStat.AttackDamage });
            Check("TSO-21-World", new TarotMilestone(TarotMilestoneMetric.EnteredNewGamePlus, 1),
                new TarotMilestone(TarotMilestoneMetric.NewGamePlusWaveClears, 1), partyWaves,
                new[] { 1f, 2f, 3f, 4f, 5f, 6f }, hero, stats: new[] { CombatStat.Vitality, CombatStat.Strength,
                    CombatStat.Dexterity, CombatStat.Intelligence, CombatStat.Faith, CombatStat.Endurance,
                    CombatStat.Willpower, CombatStat.Constitution, CombatStat.Luck });
        }

        [Test]
        public void RankedTarotRequiresSixOrderedRanksWithOneCardId()
        {
            var death = new TarotMilestone(TarotMilestoneMetric.TaggedEnemyKills, 10, enemyTag: EnemyTags.Undead);
            int[] thresholds = { 0, 20, 50, 100, 175, 300 };
            var ranks = new TarotRankDefinition[TarotDefinition.MaxRank];
            for (int index = 0; index < ranks.Length; index++)
            {
                TarotMilestone milestone = index == 0 ? null : new TarotMilestone(
                    TarotMilestoneMetric.TaggedEnemyKills, thresholds[index], enemyTag: EnemyTags.Undead);
                ranks[index] = new TarotRankDefinition(Effect("tarot.death", index), milestone,
                    TarotTarget.EnemyParty, TarotEffectTrigger.FirstEnemyDeath);
            }

            var card = new TarotDefinition(death, ranks);
            Assert.That(card.Id, Is.EqualTo("tarot.death"));
            Assert.That(card.Unlock.EnemyTag, Is.EqualTo(EnemyTags.Undead));
            for (int index = 0; index < ranks.Length; index++)
                Assert.That(card.GetRank(index + 1), Is.SameAs(ranks[index]));
            Assert.That(card.GetRank(6).Target, Is.EqualTo(TarotTarget.EnemyParty));
            Assert.Throws<System.ArgumentException>(() => new TarotDefinition(death, new[] { ranks[0] }));
            Assert.Throws<System.ArgumentException>(() => new TarotCatalog(new[] { card, card }));

            TarotRankDefinition lastRank = ranks[5];
            ranks[5] = null;
            Assert.Throws<System.ArgumentException>(() => new TarotDefinition(death, ranks));
            ranks[5] = ranks[4];
            Assert.Throws<System.ArgumentException>(() => new TarotDefinition(death, ranks));
            Assert.That(card.GetRank(6), Is.SameAs(lastRank));
        }

        [Test]
        public void MigratedBossDialogueAssetsLoadFromTheCatalog()
        {
            var catalog = new HashSet<OverlayHeroes.Runtime.DialogueAsset>(
                UnityEngine.Resources.LoadAll<OverlayHeroes.Runtime.DialogueAsset>("Dialogue"));
            Assert.That(catalog, Is.Not.Empty);
            var ids = new HashSet<string>();
            foreach (var asset in catalog)
            {
                Assert.That(asset.Id, Is.Not.Empty);
                Assert.That(ids.Add(asset.Id), Is.True, asset.Id);
                Assert.That(asset.Exchanges, Is.Not.Empty, asset.Id);
            }
            int references = 0;
            foreach (var zone in OverlayHeroes.Runtime.RuntimeAssets.Catalog.zones)
                foreach (var level in zone.levels)
                    foreach (var asset in level.Conversations)
                    {
                        Assert.That(asset, Is.Not.Null, level.name);
                        references++;
                    }
            Assert.That(references, Is.GreaterThan(0));
        }

        [Test]
        public void ItemCatalogKeepsAuthoredBasesPrefixesAndSuffixesSeparate()
        {
            var baseItem = new ItemBaseDefinition("weapon.sword", "item.sword", new[] { Modifier("base", 2f) });
            var prefix = new ItemAffixDefinition("prefix.strong", "affix.strong", ItemAffixKind.Prefix,
                new[] { Modifier("prefix", 3f) });
            var suffix = new ItemAffixDefinition("suffix.frost", "affix.frost", ItemAffixKind.Suffix,
                new[] { Modifier("suffix", 4f) });

            var catalog = new ItemCatalog(new[] { baseItem }, new[] { prefix }, new[] { suffix });

            Assert.That(catalog.BaseItems, Is.EqualTo(new[] { baseItem }));
            Assert.That(catalog.Prefixes, Is.EqualTo(new[] { prefix }));
            Assert.That(catalog.Suffixes, Is.EqualTo(new[] { suffix }));
            Assert.Throws<System.ArgumentException>(() =>
                new ItemCatalog(new[] { baseItem }, new[] { suffix }, new[] { prefix }));
        }

        [Test]
        public void AuthoredTarotUnlocksWithoutCapacityAndAppliesToEveryHero()
        {
            var firstHero = new ModifierSet();
            var secondHero = new ModifierSet();
            var definition = new TarotDefinition(Effect("tarot.strength", 3f));
            var collection = new TarotCollection(new TarotCatalog(new[] { definition }));
            Assert.That(collection.Unlock(definition.Id), Is.True);
            Assert.That(collection.Unlock(definition.Id), Is.False);
            Assert.That(collection.Unlock("tarot.not_authored"), Is.False);
            using var tarot = new PartyTarotLoadout(1);
            tarot.AddHero(firstHero);
            tarot.AddHero(secondHero);
            tarot.Equip(0, definition);
            Assert.That(firstHero.Evaluate(CombatStat.AttackDamage, 10f), Is.EqualTo(13f));
            Assert.That(secondHero.Evaluate(CombatStat.AttackDamage, 10f), Is.EqualTo(13f));
            tarot.Unequip(0);
            Assert.That(firstHero.Evaluate(CombatStat.AttackDamage, 10f), Is.EqualTo(10f));
            Assert.That(collection.Unlocked, Has.Count.EqualTo(1));
        }

        [Test]
        public void TarotCollectionAcceptsEveryAuthoredUnlockWithoutInventoryCapacity()
        {
            var definitions = new List<TarotDefinition>();
            for (int i = 0; i < 20; i++)
                definitions.Add(new TarotDefinition(Effect("tarot." + i, 0f)));
            var collection = new TarotCollection(new TarotCatalog(definitions));
            foreach (TarotDefinition definition in definitions)
                Assert.That(collection.Unlock(definition.Id), Is.True);
            Assert.That(collection.Unlocked, Has.Count.EqualTo(20));
        }

        [Test]
        public void ActiveEffectsRespectChargesAndCooldownAndCanBeRemoved()
        {
            var modifiers = new ModifierSet();
            var definition = new EffectDefinition("active", "effect.active", EffectActivation.Active,
                new[] { Modifier("active", 2f) }, 5d, 2);
            using var state = new ActiveEffectState(definition);
            Assert.That(state.TryActivate(0d, modifiers), Is.True);
            Assert.That(state.TryActivate(1d, modifiers), Is.False);
            Assert.That(state.TryActivate(5d, modifiers), Is.True);
            Assert.That(state.TryActivate(10d, modifiers), Is.False);
            state.Clear();
            Assert.That(modifiers.Evaluate(CombatStat.AttackDamage, 10f), Is.EqualTo(10f));
        }

        [Test]
        public void DialogueOwnsSelectionQueuePauseAdvanceAndSkip()
        {
            var pauseStates = new List<bool>();
            var coordinator = new DialogueCoordinator<string>(pauseStates.Add);
            var first = Line("dialogue.test.first");
            var second = Line("dialogue.test.second");
            coordinator.Enqueue(first);
            coordinator.Enqueue(second);

            Assert.That(coordinator.IsActive, Is.True);
            Assert.That(coordinator.Current.Value.Text.Key, Is.EqualTo("dialogue.test.first.text"));
            coordinator.Advance();
            Assert.That(coordinator.Current.Value.Text.Key, Is.EqualTo("dialogue.test.second.text"));
            coordinator.Skip();
            Assert.That(coordinator.IsActive, Is.False);
            Assert.That(pauseStates, Is.EqualTo(new[] { true, true, false }));
            Assert.That(DialogueCoordinator<string>.Select(new[] { "no", "yes" }, value => value == "yes", .1f), Is.EqualTo("yes"));
        }

        [Test]
        public void DialogueMarksConversationOnlyWhenItsFirstLineBecomesCurrent()
        {
            var coordinator = new DialogueCoordinator<string>(_ => { });
            var lines = new[] { Line("dialogue.test.first"), Line("dialogue.test.second") };
            int conversationsShown = 0;

            coordinator.Enqueue(Line("dialogue.test.blocking"));
            coordinator.EnqueueRange(lines, () => conversationsShown++);
            Assert.That(conversationsShown, Is.Zero);
            coordinator.Skip();
            Assert.That(conversationsShown, Is.Zero);

            coordinator.EnqueueRange(lines, () => conversationsShown++);
            Assert.That(conversationsShown, Is.EqualTo(1));
            coordinator.Advance();
            Assert.That(conversationsShown, Is.EqualTo(1));
        }

        static EffectDefinition Effect(string id, float amount) => new EffectDefinition(id,
            "tarot.test.name", EffectActivation.Passive, new[] { Modifier(id, amount) });

        static CombatModifier Modifier(string id, float amount) => new CombatModifier(id,
            CombatStat.AttackDamage, ModifierOperation.Add, amount, id, ModifierStackingPolicy.Stack);

        static DialogueLine<string> Line(string key) => new DialogueLine<string>(
            new LocalizedText(key + ".speaker", "Speaker"), new LocalizedText(key + ".text", "Text"), "portrait", true);

    }
}
