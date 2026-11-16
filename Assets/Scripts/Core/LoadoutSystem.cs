using System;
using System.Collections.Generic;
using OverlayHeroes.Combat;

namespace OverlayHeroes.Loadouts
{
    public enum EffectActivation { Passive, Triggered, Active }
    public enum InventoryAddResult { Stored, Pending }
    public enum ItemRarity { Common, Uncommon, Rare, Epic, Legendary }
    public enum ItemAffixKind { Prefix, Suffix }

    public sealed class EffectDefinition
    {
        public EffectDefinition(string id, string localizationKey, EffectActivation activation,
            IReadOnlyList<CombatModifier> modifiers, double cooldownSeconds = 0d, int charges = 0)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("An effect id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(localizationKey)) throw new ArgumentException("A localization key is required.", nameof(localizationKey));
            if (cooldownSeconds < 0d || charges < 0) throw new ArgumentOutOfRangeException();
            Id = id;
            LocalizationKey = localizationKey;
            Activation = activation;
            Modifiers = modifiers ?? Array.Empty<CombatModifier>();
            CooldownSeconds = cooldownSeconds;
            Charges = charges;
        }

        public string Id { get; }
        public string LocalizationKey { get; }
        public EffectActivation Activation { get; }
        public IReadOnlyList<CombatModifier> Modifiers { get; }
        public double CooldownSeconds { get; }
        public int Charges { get; }
    }

    public sealed class TarotDefinition
    {
        public TarotDefinition(EffectDefinition effect) => Effect = effect ?? throw new ArgumentNullException(nameof(effect));
        public string Id => Effect.Id;
        public string LocalizationKey => Effect.LocalizationKey;
        public EffectDefinition Effect { get; }
    }

    public sealed class TarotCatalog
    {
        private readonly List<TarotDefinition> definitions;
        public TarotCatalog(IReadOnlyList<TarotDefinition> definitions)
        {
            if (definitions == null) throw new ArgumentNullException(nameof(definitions));
            this.definitions = new List<TarotDefinition>();
            foreach (TarotDefinition definition in definitions)
            {
                if (definition == null) throw new ArgumentException("Tarot definitions cannot be null.", nameof(definitions));
                if (this.definitions.Exists(existing => existing.Id == definition.Id))
                    throw new ArgumentException($"Duplicate tarot id '{definition.Id}'.", nameof(definitions));
                this.definitions.Add(definition);
            }
        }
        public IReadOnlyList<TarotDefinition> Definitions => definitions;
        public TarotDefinition Find(string id) => definitions.Find(card => card.Id == id);
    }

    public sealed class TarotCollection
    {
        private readonly TarotCatalog catalog;
        private readonly List<TarotDefinition> unlocked = new List<TarotDefinition>();
        public TarotCollection(TarotCatalog catalog) => this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        public IReadOnlyList<TarotDefinition> Unlocked => unlocked;
        public bool Unlock(string cardId)
        {
            TarotDefinition card = catalog.Find(cardId);
            if (card == null) return false;
            if (unlocked.Exists(existing => existing.Id == cardId)) return false;
            unlocked.Add(card);
            return true;
        }
        public bool IsUnlocked(string id) => unlocked.Exists(card => card.Id == id);
    }

    public sealed class ItemBaseDefinition
    {
        public ItemBaseDefinition(string id, string localizationKey, IReadOnlyList<CombatModifier> modifiers)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(localizationKey))
                throw new ArgumentException("Item definition id and localization key are required.");
            Id = id;
            LocalizationKey = localizationKey;
            Modifiers = modifiers ?? Array.Empty<CombatModifier>();
        }
        public string Id { get; }
        public string LocalizationKey { get; }
        public IReadOnlyList<CombatModifier> Modifiers { get; }
    }

    public sealed class ItemAffixDefinition
    {
        public ItemAffixDefinition(string id, string localizationKey, ItemAffixKind kind,
            IReadOnlyList<CombatModifier> modifiers)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(localizationKey))
                throw new ArgumentException("Affix id and localization key are required.");
            Id = id; LocalizationKey = localizationKey; Kind = kind;
            Modifiers = modifiers ?? Array.Empty<CombatModifier>();
        }
        public string Id { get; }
        public string LocalizationKey { get; }
        public ItemAffixKind Kind { get; }
        public IReadOnlyList<CombatModifier> Modifiers { get; }
    }

    public sealed class ItemInstance
    {
        internal ItemInstance(string instanceId, ItemBaseDefinition baseItem, ItemAffixDefinition prefix,
            ItemAffixDefinition suffix, ItemRarity rarity, IReadOnlyList<CombatModifier> modifiers)
        {
            InstanceId = instanceId;
            BaseItem = baseItem;
            Prefix = prefix;
            Suffix = suffix;
            Rarity = rarity;
            Modifiers = modifiers;
        }

        public string InstanceId { get; }
        public ItemBaseDefinition BaseItem { get; }
        public ItemAffixDefinition Prefix { get; }
        public ItemAffixDefinition Suffix { get; }
        public ItemRarity Rarity { get; }
        public IReadOnlyList<CombatModifier> Modifiers { get; }
        public bool IsFavorite { get; set; }
    }

    public sealed class ItemCatalog
    {
        public ItemCatalog(IReadOnlyList<ItemBaseDefinition> baseItems,
            IReadOnlyList<ItemAffixDefinition> prefixes, IReadOnlyList<ItemAffixDefinition> suffixes)
        {
            BaseItems = CopyRequired(baseItems, nameof(baseItems));
            Prefixes = CopyOptional(prefixes, ItemAffixKind.Prefix, nameof(prefixes));
            Suffixes = CopyOptional(suffixes, ItemAffixKind.Suffix, nameof(suffixes));
        }

        public IReadOnlyList<ItemBaseDefinition> BaseItems { get; }
        public IReadOnlyList<ItemAffixDefinition> Prefixes { get; }
        public IReadOnlyList<ItemAffixDefinition> Suffixes { get; }

        private static IReadOnlyList<ItemBaseDefinition> CopyRequired(IReadOnlyList<ItemBaseDefinition> source, string name)
        {
            if (source == null || source.Count == 0) throw new ArgumentException("At least one base item is required.", name);
            var result = new List<ItemBaseDefinition>();
            foreach (ItemBaseDefinition definition in source)
            {
                if (definition == null) throw new ArgumentException("Item definitions cannot be null.", name);
                if (result.Exists(existing => existing.Id == definition.Id)) throw new ArgumentException($"Duplicate item id '{definition.Id}'.", name);
                result.Add(definition);
            }
            return result;
        }

        private static IReadOnlyList<ItemAffixDefinition> CopyOptional(IReadOnlyList<ItemAffixDefinition> source,
            ItemAffixKind kind, string name)
        {
            var result = new List<ItemAffixDefinition>();
            if (source == null) return result;
            foreach (ItemAffixDefinition definition in source)
            {
                if (definition == null || definition.Kind != kind) throw new ArgumentException($"{name} contains the wrong affix kind.", name);
                if (result.Exists(existing => existing.Id == definition.Id)) throw new ArgumentException($"Duplicate affix id '{definition.Id}'.", name);
                result.Add(definition);
            }
            return result;
        }
    }

    public sealed class ItemGenerationRules
    {
        public int AffixCount(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common: return 0;
                case ItemRarity.Uncommon: return 1;
                default: return 2;
            }
        }
    }

    public static class ItemGenerator
    {
        public static ItemInstance Generate(string instanceId, ItemBaseDefinition baseItem,
            ItemAffixDefinition prefix, ItemAffixDefinition suffix, ItemRarity rarity)
        {
            if (string.IsNullOrWhiteSpace(instanceId)) throw new ArgumentException("An instance id is required.", nameof(instanceId));
            if (baseItem == null) throw new ArgumentNullException(nameof(baseItem));
            if (prefix != null && prefix.Kind != ItemAffixKind.Prefix) throw new ArgumentException("Prefix slot requires a prefix.", nameof(prefix));
            if (suffix != null && suffix.Kind != ItemAffixKind.Suffix) throw new ArgumentException("Suffix slot requires a suffix.", nameof(suffix));
            var modifiers = new List<CombatModifier>(baseItem.Modifiers);
            if (prefix != null) modifiers.AddRange(prefix.Modifiers);
            if (suffix != null) modifiers.AddRange(suffix.Modifiers);
            return new ItemInstance(instanceId, baseItem, prefix, suffix, rarity, modifiers);
        }

        public static ItemInstance Generate(string instanceId, ItemCatalog catalog, ItemRarity rarity,
            IRandomSource random, ItemGenerationRules rules = null)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (random == null) throw new ArgumentNullException(nameof(random));
            rules = rules ?? new ItemGenerationRules();
            ItemBaseDefinition baseItem = Pick(catalog.BaseItems, random);
            int affixCount = rules.AffixCount(rarity);
            ItemAffixDefinition prefix = null;
            ItemAffixDefinition suffix = null;
            if (affixCount == 1)
            {
                bool usePrefix = random.NextUnit() < .5f;
                if (usePrefix && catalog.Prefixes.Count > 0) prefix = Pick(catalog.Prefixes, random);
                else if (catalog.Suffixes.Count > 0) suffix = Pick(catalog.Suffixes, random);
                else if (catalog.Prefixes.Count > 0) prefix = Pick(catalog.Prefixes, random);
            }
            else if (affixCount >= 2)
            {
                if (catalog.Prefixes.Count > 0) prefix = Pick(catalog.Prefixes, random);
                if (catalog.Suffixes.Count > 0) suffix = Pick(catalog.Suffixes, random);
            }
            return Generate(instanceId, baseItem, prefix, suffix, rarity);
        }

        private static T Pick<T>(IReadOnlyList<T> values, IRandomSource random) =>
            values[Math.Min(values.Count - 1, (int)(Math.Max(0f, Math.Min(.999999f, random.NextUnit())) * values.Count))];
    }

    internal sealed class CapacityStore<T> where T : class
    {
        private readonly List<T> owned = new List<T>();
        private readonly List<T> pending = new List<T>();

        public CapacityStore(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            Capacity = capacity;
        }

        public int Capacity { get; }
        public IReadOnlyList<T> Owned => owned;
        public IReadOnlyList<T> Pending => pending;

        public InventoryAddResult Add(T item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (owned.Count < Capacity)
            {
                owned.Add(item);
                return InventoryAddResult.Stored;
            }
            pending.Add(item);
            return InventoryAddResult.Pending;
        }

        public bool Remove(T item) => owned.Remove(item);

        public bool ResolvePending(T pendingItem, T replacedItem = null)
        {
            if (!pending.Remove(pendingItem)) return false;
            if (replacedItem != null && !owned.Remove(replacedItem))
            {
                pending.Add(pendingItem);
                return false;
            }
            if (owned.Count >= Capacity)
            {
                pending.Add(pendingItem);
                return false;
            }
            owned.Add(pendingItem);
            return true;
        }
    }

    public sealed class LootInventory
    {
        public const int Capacity = 12;
        private readonly CapacityStore<ItemInstance> store = new CapacityStore<ItemInstance>(Capacity);
        public IReadOnlyList<ItemInstance> Items => store.Owned;
        public IReadOnlyList<ItemInstance> PendingLoot => store.Pending;
        public InventoryAddResult AddLoot(ItemInstance item) => store.Add(item);
        public bool Remove(ItemInstance item) => store.Remove(item);
        public bool ResolvePending(ItemInstance pending, ItemInstance replaced = null) => store.ResolvePending(pending, replaced);
    }

    public sealed class ItemLootSystem
    {
        private readonly ItemCatalog catalog;
        private readonly IRandomSource random;
        private readonly ItemGenerationRules rules;
        private long nextInstanceId;

        public ItemLootSystem(ItemCatalog catalog, IRandomSource random, LootInventory inventory = null,
            ItemGenerationRules rules = null)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.rules = rules ?? new ItemGenerationRules();
            Inventory = inventory ?? new LootInventory();
        }

        public LootInventory Inventory { get; }

        public ItemInstance Drop(ItemRarity rarity)
        {
            string instanceId = "loot." + (++nextInstanceId);
            ItemInstance item = ItemGenerator.Generate(instanceId, catalog, rarity, random, rules);
            Inventory.AddLoot(item);
            return item;
        }
    }

    public sealed class ModifierLoadout : IDisposable
    {
        private readonly ModifierSet target;
        private readonly EffectDefinition[] equipped;
        private readonly List<IDisposable>[] handles;

        public ModifierLoadout(int slotCount, ModifierSet target)
        {
            if (slotCount < 1) throw new ArgumentOutOfRangeException(nameof(slotCount));
            this.target = target ?? throw new ArgumentNullException(nameof(target));
            equipped = new EffectDefinition[slotCount];
            handles = new List<IDisposable>[slotCount];
        }

        public int SlotCount => equipped.Length;
        public EffectDefinition Get(int slot) { ValidateSlot(slot); return equipped[slot]; }

        public void Equip(int slot, EffectDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            Unequip(slot);
            equipped[slot] = definition;
            handles[slot] = new List<IDisposable>();
            if (definition.Activation != EffectActivation.Passive) return;
            foreach (CombatModifier modifier in definition.Modifiers)
                handles[slot].Add(target.Apply(modifier));
        }

        public void Unequip(int slot)
        {
            ValidateSlot(slot);
            if (handles[slot] != null)
                foreach (IDisposable handle in handles[slot]) handle.Dispose();
            handles[slot] = null;
            equipped[slot] = null;
        }

        public void Dispose()
        {
            for (int slot = 0; slot < equipped.Length; slot++) Unequip(slot);
        }

        private void ValidateSlot(int slot)
        {
            if (slot < 0 || slot >= equipped.Length) throw new ArgumentOutOfRangeException(nameof(slot));
        }
    }

    public sealed class PartyTarotLoadout : IDisposable
    {
        private readonly TarotDefinition[] equipped;
        private readonly Dictionary<ModifierSet, ModifierLoadout> heroes = new Dictionary<ModifierSet, ModifierLoadout>();

        public PartyTarotLoadout(int slotCount)
        {
            if (slotCount < 1) throw new ArgumentOutOfRangeException(nameof(slotCount));
            equipped = new TarotDefinition[slotCount];
        }

        public void AddHero(ModifierSet hero)
        {
            if (hero == null) throw new ArgumentNullException(nameof(hero));
            if (heroes.ContainsKey(hero)) return;
            var loadout = new ModifierLoadout(equipped.Length, hero);
            heroes.Add(hero, loadout);
            for (int slot = 0; slot < equipped.Length; slot++)
                if (equipped[slot] != null) loadout.Equip(slot, equipped[slot].Effect);
        }

        public void RemoveHero(ModifierSet hero)
        {
            if (hero != null && heroes.TryGetValue(hero, out ModifierLoadout loadout))
            { loadout.Dispose(); heroes.Remove(hero); }
        }

        public void Equip(int slot, TarotDefinition card)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));
            if (slot < 0 || slot >= equipped.Length) throw new ArgumentOutOfRangeException(nameof(slot));
            equipped[slot] = card;
            foreach (ModifierLoadout loadout in heroes.Values) loadout.Equip(slot, card.Effect);
        }

        public void Unequip(int slot)
        {
            if (slot < 0 || slot >= equipped.Length) throw new ArgumentOutOfRangeException(nameof(slot));
            equipped[slot] = null;
            foreach (ModifierLoadout loadout in heroes.Values) loadout.Unequip(slot);
        }

        public TarotDefinition Get(int slot) => equipped[slot];
        public void Dispose() { foreach (ModifierLoadout loadout in heroes.Values) loadout.Dispose(); heroes.Clear(); }
    }

    public sealed class HeroItemLoadout : IDisposable
    {
        public const int SlotCount = 2;
        private readonly ModifierLoadout loadout;
        public HeroItemLoadout(ModifierSet target) => loadout = new ModifierLoadout(SlotCount, target);
        public void Equip(int slot, ItemInstance item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            loadout.Equip(slot, new EffectDefinition(item.InstanceId, item.BaseItem.LocalizationKey,
                EffectActivation.Passive, item.Modifiers));
        }
        public void Unequip(int slot) => loadout.Unequip(slot);
        public void Dispose() => loadout.Dispose();
    }

    public sealed class ActiveEffectState : IDisposable
    {
        private readonly EffectDefinition definition;
        private readonly List<IDisposable> handles = new List<IDisposable>();
        private int chargesUsed;
        private double readyAt;

        public ActiveEffectState(EffectDefinition definition) =>
            this.definition = definition ?? throw new ArgumentNullException(nameof(definition));

        public int RemainingCharges => definition.Charges == 0 ? int.MaxValue : definition.Charges - chargesUsed;

        public bool TryActivate(double now, ModifierSet target)
        {
            if (definition.Activation == EffectActivation.Passive || now < readyAt || RemainingCharges <= 0)
                return false;
            Clear();
            foreach (CombatModifier modifier in definition.Modifiers) handles.Add(target.Apply(modifier));
            chargesUsed++;
            readyAt = now + definition.CooldownSeconds;
            return true;
        }

        public void Clear()
        {
            foreach (IDisposable handle in handles) handle.Dispose();
            handles.Clear();
        }

        public void Dispose() => Clear();
    }
}
