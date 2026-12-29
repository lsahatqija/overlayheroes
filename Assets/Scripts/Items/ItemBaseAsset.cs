using System;
using System.Collections.Generic;
using OverlayHeroes.Loadouts;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    public enum HeroMilestoneMetric { None, Level, Kills, DamageDealt, HealingDealt, DamageTaken }

    [CreateAssetMenu(fileName = "New Item Base", menuName = "Items/Base Definition")]
    public sealed class ItemBaseAsset : ScriptableObject
    {
        [SerializeField] private string itemId;
        [SerializeField] private string nameKey;
        [SerializeField] private bool excludeFromOrdinaryDrops;
        [SerializeField] private EnemyClass dropSource;
        [SerializeField] private HeroClass heroSource;
        [SerializeField] private HeroMilestoneMetric heroMilestoneMetric;
        [SerializeField, Min(0)] private int heroMilestoneInterval;
        [SerializeField, Min(0)] private float levelScaling = 1f;
        [SerializeField] private List<ItemIconEntry> icons = new List<ItemIconEntry>();
        [SerializeField] private List<ItemTierAuthoring> rarityTiers = new List<ItemTierAuthoring>();

        public string ItemId => itemId;
        public string NameKey => nameKey;
        public EnemyClass DropSource => dropSource;
        public HeroClass HeroSource => heroSource;
        public HeroMilestoneMetric HeroMilestoneMetric => heroMilestoneMetric;
        public int HeroMilestoneInterval => heroMilestoneInterval;
        [Min(0)] public int essenceSaleValue = 10;

        public ItemBaseDefinition CreateDefinition() => new ItemBaseDefinition(itemId, nameKey,
            null, CreateTemplate());

        public Sprite ResolveIcon(string iconId)
        {
            foreach (ItemIconEntry icon in icons)
                if (icon != null && icon.id == iconId) return icon.sprite;
            return null;
        }

        private ItemTemplate CreateTemplate()
        {
            var tiers = new List<ItemTierDefinition>();
            foreach (ItemTierAuthoring tier in rarityTiers)
            {
                if (tier == null) throw new ArgumentException("Missing rarity tier.");
                if (!tier.disabled) tiers.Add(tier.CreateDefinition());
            }

            var iconIds = new List<string>();
            foreach (ItemIconEntry icon in icons)
            {
                if (icon == null || icon.sprite == null)
                    throw new ArgumentException("Each icon entry needs a sprite.");
                iconIds.Add(icon.id);
            }
            return new ItemTemplate(iconIds, essenceSaleValue, levelScaling, tiers,
                excludeFromOrdinaryDrops || heroSource != HeroClass.None);
        }

        [Serializable]
        private sealed class ItemIconEntry
        {
            public string id;
            public Sprite sprite;
        }

        [Serializable]
        private sealed class ItemTierAuthoring
        {
            public ItemRarity rarity;
            // Existing serialized tiers are enabled when this field is absent.
            public bool disabled;
            [Min(0)] public float rankModifier = 1f;
            [Min(0)] public float saleMultiplier = 1f;
            [Min(0)] public int positiveCount;
            public bool distinctPositives;
            public List<ItemAffixEntry> positiveEffects = new List<ItemAffixEntry>();
            [Min(0)] public int negativeCount;
            [Range(0, 1)] public float skipNegativeChance;
            public bool bonusPositiveWithNegative;
            public List<ItemAffixEntry> negativeEffects = new List<ItemAffixEntry>();

            public ItemTierDefinition CreateDefinition() => new ItemTierDefinition(rarity,
                CreatePool(positiveCount, positiveEffects), CreatePool(negativeCount, negativeEffects), saleMultiplier,
                rankModifier, skipNegativeChance, bonusPositiveWithNegative, distinctPositives);

            private static ItemEffectPool CreatePool(int count, List<ItemAffixEntry> entries)
            {
                var rolls = new List<ItemEffectRoll>();
                foreach (ItemAffixEntry entry in entries)
                {
                    if (entry == null || entry.affix == null)
                        throw new ArgumentException("Effect pools cannot contain missing affix references.");
                    rolls.Add(entry.affix.CreateRoll(entry.weight));
                }
                return new ItemEffectPool(count, rolls);
            }
        }

        [Serializable]
        private sealed class ItemAffixEntry
        {
            public ItemAffixAsset affix;
            [Min(0), Tooltip("Relative roll weight for this affix in this item's rarity pool.")]
            public float weight = 1f;
        }
    }
}
