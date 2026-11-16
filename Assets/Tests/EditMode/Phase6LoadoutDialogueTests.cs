using System.Collections.Generic;
using NUnit.Framework;
using OverlayHeroes.Combat;
using OverlayHeroes.Dialogue;
using OverlayHeroes.Loadouts;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class Phase6LoadoutDialogueTests
    {
        [Test]
        public void InventoryOwnershipIsIndependentFromEquippedEffectsAndOverflowIsPending()
        {
            var first = Item("first", 5f);
            var overflow = Item("overflow", 7f);
            var inventory = new LootInventory();
            var modifiers = new ModifierSet();
            using var loadout = new HeroItemLoadout(modifiers);

            Assert.That(inventory.AddLoot(first), Is.EqualTo(InventoryAddResult.Stored));
            for (int i = 1; i < LootInventory.Capacity; i++)
                inventory.AddLoot(Item("filler" + i, 0f));
            Assert.That(inventory.AddLoot(overflow), Is.EqualTo(InventoryAddResult.Pending));
            loadout.Equip(0, first);
            Assert.That(modifiers.Evaluate(CombatStat.AttackDamage, 10f), Is.EqualTo(15f));

            Assert.That(inventory.Remove(first), Is.True);
            Assert.That(modifiers.Evaluate(CombatStat.AttackDamage, 10f), Is.EqualTo(15f));
            loadout.Unequip(0);
            Assert.That(modifiers.Evaluate(CombatStat.AttackDamage, 10f), Is.EqualTo(10f));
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
        public void LootItemsAreGeneratedFromBasePrefixSuffixAndRarityForOneHero()
        {
            var baseItem = new ItemBaseDefinition("weapon.sword", "item.sword", new[] { Modifier("base", 2f) });
            var prefix = new ItemAffixDefinition("prefix.strong", "affix.strong", ItemAffixKind.Prefix,
                new[] { Modifier("prefix", 3f) });
            var suffix = new ItemAffixDefinition("suffix.frost", "affix.frost", ItemAffixKind.Suffix,
                new[] { Modifier("suffix", 4f) });
            ItemInstance item = ItemGenerator.Generate("drop.1", baseItem, prefix, suffix, ItemRarity.Rare);
            var equippedHero = new ModifierSet();
            var otherHero = new ModifierSet();
            using var loadout = new HeroItemLoadout(equippedHero);
            loadout.Equip(0, item);

            Assert.That(item.BaseItem, Is.SameAs(baseItem));
            Assert.That(item.Prefix, Is.SameAs(prefix));
            Assert.That(item.Suffix, Is.SameAs(suffix));
            Assert.That(item.Rarity, Is.EqualTo(ItemRarity.Rare));
            Assert.That(equippedHero.Evaluate(CombatStat.AttackDamage, 10f), Is.EqualTo(19f));
            Assert.That(otherHero.Evaluate(CombatStat.AttackDamage, 10f), Is.EqualTo(10f));
        }

        [Test]
        public void EnemyLootPipelineRollsOnlyAuthoredPartsIntoDedicatedInventory()
        {
            var baseItem = new ItemBaseDefinition("armor.mail", "item.mail", new[] { Modifier("base", 1f) });
            var prefix = new ItemAffixDefinition("prefix.stalwart", "affix.stalwart", ItemAffixKind.Prefix,
                new[] { Modifier("prefix", 2f) });
            var suffix = new ItemAffixDefinition("suffix.thorns", "affix.thorns", ItemAffixKind.Suffix,
                new[] { Modifier("suffix", 3f) });
            var catalog = new ItemCatalog(new[] { baseItem }, new[] { prefix }, new[] { suffix });
            var loot = new ItemLootSystem(catalog, new FixedRandom(.25f));

            ItemInstance dropped = loot.Drop(ItemRarity.Rare);

            Assert.That(dropped.InstanceId, Is.EqualTo("loot.1"));
            Assert.That(dropped.BaseItem, Is.SameAs(baseItem));
            Assert.That(dropped.Prefix, Is.SameAs(prefix));
            Assert.That(dropped.Suffix, Is.SameAs(suffix));
            Assert.That(loot.Inventory.Items, Has.Count.EqualTo(1));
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

        static ItemInstance Item(string id, float amount) => ItemGenerator.Generate(id,
            new ItemBaseDefinition("item.definition", "item.test.name", new[] { Modifier(id, amount) }),
            null, null, ItemRarity.Common);

        static EffectDefinition Effect(string id, float amount) => new EffectDefinition(id,
            "tarot.test.name", EffectActivation.Passive, new[] { Modifier(id, amount) });

        static CombatModifier Modifier(string id, float amount) => new CombatModifier(id,
            CombatStat.AttackDamage, ModifierOperation.Add, amount, id, ModifierStackingPolicy.Stack);

        static DialogueLine<string> Line(string key) => new DialogueLine<string>(
            new LocalizedText(key + ".speaker", "Speaker"), new LocalizedText(key + ".text", "Text"), "portrait", true);

        sealed class FixedRandom : IRandomSource
        {
            readonly float value;
            public FixedRandom(float value) => this.value = value;
            public float NextUnit() => value;
        }
    }
}
