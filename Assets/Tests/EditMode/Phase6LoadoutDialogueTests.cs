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
        public void TarotAssetsHaveExplicitUniqueIds()
        {
            TarotCard[] cards = UnityEngine.Resources.LoadAll<TarotCard>("TarotCards");
            Assert.That(cards, Has.Length.EqualTo(22));
            var definitions = new List<TarotDefinition>();
            foreach (TarotCard card in cards)
            {
                Assert.That(card.cardId, Is.Not.Null.And.Not.Empty, card.name);
                TarotDefinition definition = card.CreateDefinition();
                Assert.That(definition.Id, Is.EqualTo(card.cardId));
                definitions.Add(definition);
            }
            var catalog = new TarotCatalog(definitions);
            Assert.That(catalog.Definitions, Has.Count.EqualTo(cards.Length));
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
