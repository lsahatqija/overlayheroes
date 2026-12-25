using System;
using System.Collections.Generic;
using OverlayHeroes.Combat;

namespace OverlayHeroes.Loadouts
{
    public enum ItemRarity { Common, Uncommon, Rare, Epic, Legendary, Unique }

    public sealed class ItemEffectRoll
    {
        public ItemEffectRoll(ItemAffixKind kind, EffectDefinition effect, float weight,
            string prefixName = null, string suffixName = null)
        {
            Kind = kind;
            if (effect == null) throw new ArgumentNullException(nameof(effect));
            if (!(weight > 0f) || float.IsInfinity(weight))
                throw new ArgumentException("Effect weights must be finite and positive.", nameof(weight));
            if (!Enum.IsDefined(typeof(ItemAffixKind), kind) ||
                !Enum.IsDefined(typeof(EffectActivation), effect.Activation) ||
                double.IsNaN(effect.CooldownSeconds) || effect.CooldownSeconds > float.MaxValue ||
                effect.Modifiers.Count == 0)
                throw new ArgumentException($"Invalid effect '{effect.Id}'.");
            foreach (CombatModifier modifier in effect.Modifiers)
            {
                if (!Enum.IsDefined(typeof(CombatStat), modifier.Stat) ||
                    (modifier.Operation != ModifierOperation.Add && modifier.Operation != ModifierOperation.Multiply) ||
                    modifier.StackingPolicy != ModifierStackingPolicy.Stack ||
                    float.IsNaN(modifier.Value) || float.IsInfinity(modifier.Value) ||
                    (modifier.Operation == ModifierOperation.Multiply && modifier.Value < 0f))
                    throw new ArgumentException($"Effect '{effect.Id}' requires finite additive or multiplicative stackable modifiers.");
            }
            Effect = new EffectDefinition(effect.Id, effect.LocalizationKey, effect.Activation,
                new List<CombatModifier>(effect.Modifiers).AsReadOnly(), effect.CooldownSeconds, effect.Charges);
            Weight = weight;
            if (string.IsNullOrWhiteSpace(prefixName) != string.IsNullOrWhiteSpace(suffixName))
                throw new ArgumentException($"Effect '{effect.Id}' requires both a prefix and a suffix name.");
            PrefixName = prefixName;
            SuffixName = suffixName;
        }

        public ItemAffixKind Kind { get; }
        public EffectDefinition Effect { get; }
        public float Weight { get; }
        public string PrefixName { get; }
        public string SuffixName { get; }
    }

    public sealed class ItemEffectPool
    {
        public ItemEffectPool(int count, IReadOnlyList<ItemEffectRoll> entries)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            var copy = new List<ItemEffectRoll>(entries ?? Array.Empty<ItemEffectRoll>());
            if ((count > 0 && copy.Count == 0) || copy.Contains(null))
                throw new ArgumentException("A nonzero roll count requires a populated effect pool.", nameof(entries));
            Count = count;
            Entries = copy.AsReadOnly();
        }

        public int Count { get; }
        public IReadOnlyList<ItemEffectRoll> Entries { get; }
    }

    public sealed class ItemTierDefinition
    {
        public ItemTierDefinition(ItemRarity rarity, ItemEffectPool positive, ItemEffectPool negative,
            float saleMultiplier, float rankModifier = 1f,
            float skipNegativeChance = 0f, bool bonusPositiveWithNegative = false, bool distinctPositives = false)
        {
            if (!Enum.IsDefined(typeof(ItemRarity), rarity)) throw new ArgumentOutOfRangeException(nameof(rarity));
            if (!(saleMultiplier >= 0f) || float.IsInfinity(saleMultiplier))
                throw new ArgumentOutOfRangeException(nameof(saleMultiplier));
            if (!(rankModifier > 0f) || float.IsInfinity(rankModifier))
                throw new ArgumentOutOfRangeException(nameof(rankModifier));
            Rarity = rarity;
            Positive = positive ?? throw new ArgumentNullException(nameof(positive));
            Negative = negative ?? throw new ArgumentNullException(nameof(negative));
            if (!(skipNegativeChance >= 0f && skipNegativeChance <= 1f))
                throw new ArgumentOutOfRangeException(nameof(skipNegativeChance));
            if (bonusPositiveWithNegative && Negative.Count == 0)
                throw new ArgumentException("A bonus positive requires a negative roll.");
            if (distinctPositives)
            {
                var positiveIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (ItemEffectRoll entry in Positive.Entries)
                    if (!positiveIds.Add(entry.Effect.Id))
                        throw new ArgumentException("Distinct positive pools require unique effect IDs.");
                if (positiveIds.Count < Positive.Count + (bonusPositiveWithNegative ? 1 : 0))
                    throw new ArgumentException("The pool needs enough distinct positive effects for every roll.");
            }
            SkipNegativeChance = skipNegativeChance;
            BonusPositiveWithNegative = bonusPositiveWithNegative;
            DistinctPositives = distinctPositives;
            SaleMultiplier = saleMultiplier;
            RankModifier = rankModifier;
            var effects = new Dictionary<string, ItemEffectRoll>(StringComparer.Ordinal);
            foreach (ItemEffectRoll entry in Positive.Entries) ValidateStack(effects, entry);
            foreach (ItemEffectRoll entry in Negative.Entries) ValidateStack(effects, entry);
        }

        public ItemRarity Rarity { get; }
        public ItemEffectPool Positive { get; }
        public ItemEffectPool Negative { get; }
        public float SaleMultiplier { get; }
        public float RankModifier { get; }
        public float SkipNegativeChance { get; }
        public bool BonusPositiveWithNegative { get; }
        public bool DistinctPositives { get; }

        private static void ValidateStack(Dictionary<string, ItemEffectRoll> effects, ItemEffectRoll entry)
        {
            EffectDefinition effect = entry.Effect;
            if (!effects.TryGetValue(effect.Id, out ItemEffectRoll existing))
            {
                effects.Add(effect.Id, entry);
                return;
            }

            EffectDefinition previous = existing.Effect;
            if (existing.Kind != entry.Kind || previous.LocalizationKey != effect.LocalizationKey ||
                existing.PrefixName != entry.PrefixName || existing.SuffixName != entry.SuffixName ||
                previous.Activation != effect.Activation || previous.Charges != effect.Charges ||
                previous.CooldownSeconds != effect.CooldownSeconds || previous.Modifiers.Count != effect.Modifiers.Count)
                throw new ArgumentException($"Conflicting definitions for effect '{effect.Id}'.");
            for (int i = 0; i < previous.Modifiers.Count; i++)
            {
                CombatModifier first = previous.Modifiers[i];
                CombatModifier second = effect.Modifiers[i];
                float neutral = first.Operation == ModifierOperation.Multiply ? 1f : 0f;
                if (first.Stat != second.Stat || first.Operation != second.Operation ||
                    first.StackingGroup != second.StackingGroup ||
                    Math.Sign(first.Value - neutral) != Math.Sign(second.Value - neutral))
                    throw new ArgumentException($"Conflicting modifiers for effect '{effect.Id}'.");
            }
        }
    }

    public sealed class ItemTemplate
    {
        private readonly Dictionary<ItemRarity, ItemTierDefinition> tiers = new Dictionary<ItemRarity, ItemTierDefinition>();

        public ItemTemplate(IReadOnlyList<string> iconIds, int baseCost, float levelScaling,
            IReadOnlyList<ItemTierDefinition> tiers, bool excludeFromOrdinaryDrops = false)
        {
            var icons = new List<string>(iconIds ?? Array.Empty<string>());
            if (icons.Count == 0 || icons.Exists(string.IsNullOrWhiteSpace) ||
                new HashSet<string>(icons, StringComparer.Ordinal).Count != icons.Count)
                throw new ArgumentException("A template requires distinct, nonempty icon IDs.", nameof(iconIds));
            if (baseCost < 0) throw new ArgumentOutOfRangeException(nameof(baseCost));
            if (!(levelScaling > 0f) || float.IsInfinity(levelScaling))
                throw new ArgumentOutOfRangeException(nameof(levelScaling));
            if (tiers == null || tiers.Count == 0)
                throw new ArgumentException("A template requires at least one eligible rarity.", nameof(tiers));
            foreach (ItemTierDefinition tier in tiers)
            {
                if (tier == null || this.tiers.ContainsKey(tier.Rarity))
                    throw new ArgumentException("Template rarity definitions must be present and distinct.", nameof(tiers));
                this.tiers.Add(tier.Rarity, tier);
            }
            IconIds = icons.AsReadOnly();
            BaseCost = baseCost;
            LevelScaling = levelScaling;
            ExcludeFromOrdinaryDrops = excludeFromOrdinaryDrops;
        }

        public IReadOnlyList<string> IconIds { get; }
        public int BaseCost { get; }
        public float LevelScaling { get; }
        public bool ExcludeFromOrdinaryDrops { get; }
        public bool TryGetTier(ItemRarity rarity, out ItemTierDefinition tier) => tiers.TryGetValue(rarity, out tier);
    }

    // Save and UI consumers use the rolled snapshot without consulting current balance data.
    [Serializable]
    public sealed class RolledItem
    {
        public string instanceId;
        public string itemTypeId;
        public string nameKey;
        public string iconId;
        public int level;
        public ItemRarity rarity;
        public int essenceSaleValue;
        public List<RolledItemEffect> effects = new List<RolledItemEffect>();
    }

    [Serializable]
    public sealed class RolledItemEffect
    {
        public string effectId;
        public string nameKey;
        public string prefixName;
        public string suffixName;
        public ItemAffixKind kind;
        public EffectActivation activation;
        public float cooldownSeconds;
        public int charges;
        public List<RolledItemModifier> modifiers = new List<RolledItemModifier>();
    }

    [Serializable]
    public sealed class RolledItemModifier
    {
        public CombatStat stat;
        public ModifierOperation operation;
        public float value;
        public string stackingGroup;
        public ModifierStackingPolicy stackingPolicy;

        public CombatModifier CreateModifier(string instanceId) =>
            new CombatModifier(instanceId, stat, operation, value, stackingGroup, stackingPolicy);
    }

    public sealed class ItemGenerator
    {
        private readonly ItemCatalog catalog;
        private readonly IRandomSource random;

        public ItemGenerator(ItemCatalog catalog, IRandomSource random)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public RolledItem GenerateOrdinary(string itemTypeId, ItemRarity rarity, int level)
        {
            if ((int)rarity < (int)ItemRarity.Common || (int)rarity > (int)ItemRarity.Legendary)
                throw new ArgumentOutOfRangeException(nameof(rarity));
            return Generate(itemTypeId, rarity, level);
        }

        // The reward caller determines event eligibility and supplies the level for this occurrence.
        public RolledItem GenerateUnique(string itemTypeId, int level) => Generate(itemTypeId, ItemRarity.Unique, level);

        private RolledItem Generate(string itemTypeId, ItemRarity rarity, int level)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            ItemBaseDefinition definition = catalog.FindBase(itemTypeId);
            ItemTemplate template = definition?.Template;
            if (template == null || !template.TryGetTier(rarity, out ItemTierDefinition tier))
                throw new ArgumentException($"Item type '{itemTypeId}' is not eligible for {rarity} generation.", nameof(itemTypeId));

            double levelFactor = 1d + level / 1000d;
            double levelScale = template.LevelScaling * levelFactor;
            double scale = levelScale * tier.RankModifier;
            double saleValue = template.BaseCost * levelFactor * tier.SaleMultiplier;
            var item = new RolledItem
            {
                instanceId = Guid.NewGuid().ToString("N"),
                itemTypeId = definition.Id,
                nameKey = definition.LocalizationKey,
                iconId = template.IconIds[(int)(Draw() * template.IconIds.Count)],
                level = level,
                rarity = rarity,
                essenceSaleValue = (int)Math.Min(int.MaxValue, Math.Round(saleValue, MidpointRounding.AwayFromZero))
            };
            var byEffect = new Dictionary<string, RolledItemEffect>(StringComparer.Ordinal);
            bool rollNegative = tier.Negative.Count > 0 &&
                (tier.SkipNegativeChance == 0f || Draw() >= tier.SkipNegativeChance);
            int positiveCount = tier.Positive.Count + (rollNegative && tier.BonusPositiveWithNegative ? 1 : 0);
            Roll(tier.Positive, positiveCount, scale, item, byEffect, tier.DistinctPositives);
            if (rollNegative)
                Roll(tier.Negative, tier.Negative.Count, rarity == ItemRarity.Unique ? scale : levelScale, item, byEffect);
            return item;
        }

        private void Roll(ItemEffectPool pool, int count, double scale, RolledItem item,
            Dictionary<string, RolledItemEffect> byEffect, bool distinct = false)
        {
            if (count == 0) return;
            var remaining = distinct ? new List<ItemEffectRoll>(pool.Entries) : null;
            IReadOnlyList<ItemEffectRoll> entries = remaining ?? pool.Entries;
            for (int roll = 0; roll < count; roll++)
            {
                double total = 0;
                foreach (ItemEffectRoll entry in entries) total += entry.Weight;
                double target = Draw() * total;
                ItemEffectRoll selected = entries[entries.Count - 1];
                foreach (ItemEffectRoll entry in entries)
                {
                    target -= entry.Weight;
                    if (target >= 0) continue;
                    selected = entry;
                    break;
                }
                Stack(selected, scale, item, byEffect);
                remaining?.Remove(selected);
            }
        }

        private static void Stack(ItemEffectRoll entry, double scale, RolledItem item,
            Dictionary<string, RolledItemEffect> byEffect)
        {
            EffectDefinition effect = entry.Effect;
            if (!byEffect.TryGetValue(effect.Id, out RolledItemEffect rolled))
            {
                rolled = new RolledItemEffect
                {
                    effectId = effect.Id,
                    nameKey = effect.LocalizationKey,
                    prefixName = entry.PrefixName,
                    suffixName = entry.SuffixName,
                    kind = entry.Kind,
                    activation = effect.Activation,
                    cooldownSeconds = (float)effect.CooldownSeconds,
                    charges = effect.Charges
                };
                foreach (CombatModifier modifier in effect.Modifiers)
                    rolled.modifiers.Add(new RolledItemModifier
                    {
                        stat = modifier.Stat,
                        operation = modifier.Operation,
                        stackingGroup = modifier.StackingGroup,
                        stackingPolicy = modifier.StackingPolicy,
                        value = modifier.Operation == ModifierOperation.Multiply ? 1f : 0f
                    });
                byEffect.Add(effect.Id, rolled);
                item.effects.Add(rolled);
            }
            for (int i = 0; i < effect.Modifiers.Count; i++)
            {
                RolledItemModifier modifier = rolled.modifiers[i];
                double scaled = effect.Modifiers[i].Value * scale;
                double value = modifier.operation == ModifierOperation.Multiply
                    ? modifier.value * scaled
                    : modifier.value + scaled;
                if (Math.Abs(value) > float.MaxValue)
                    throw new InvalidOperationException($"Rolled effect '{effect.Id}' exceeds the modifier range.");
                modifier.value = (float)value;
            }
        }

        private double Draw()
        {
            float value = random.NextUnit();
            if (!(value >= 0f && value <= 1f))
                throw new InvalidOperationException("Item generation requires random values between zero and one.");
            return Math.Min(value, 0.99999999d);
        }
    }
}
