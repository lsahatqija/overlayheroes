using System;
using System.Collections.Generic;
using OverlayHeroes.Loadouts;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    [CreateAssetMenu(fileName = "New Item Base", menuName = "Items/Base Definition")]
    public sealed class ItemBaseAsset : ScriptableObject
    {
        [SerializeField] private string itemId;
        [SerializeField] private string nameKey;
        [SerializeField] private Sprite sprite;
        [SerializeField] private List<CombatModifierDefinition> modifiers = new List<CombatModifierDefinition>();
        [SerializeField, Min(0)] private float levelScaling = 1f;
        [SerializeField] private List<ItemIconEntry> icons = new List<ItemIconEntry>();
        [SerializeField] private List<ItemTierAuthoring> rarityTiers = new List<ItemTierAuthoring>();

        public string ItemId => itemId;
        public string NameKey => nameKey;
        public Sprite Sprite => sprite;
        [Min(0)] public int essenceSaleValue = 10;
        public IReadOnlyList<CombatModifierDefinition> Modifiers => modifiers;

        public ItemBaseDefinition CreateDefinition() => new ItemBaseDefinition(itemId, nameKey,
            LoadoutAuthoring.CreateModifiers(itemId, modifiers), CreateTemplate());

        public Sprite ResolveIcon(string iconId)
        {
            if (iconId == itemId) return sprite;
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
            if (tiers.Count == 0) return null;

            var iconIds = new List<string>();
            if (icons.Count == 0 && sprite != null) iconIds.Add(itemId);
            foreach (ItemIconEntry icon in icons)
            {
                if (icon == null || icon.sprite == null || icon.id == itemId)
                    throw new ArgumentException("Each icon entry needs a sprite and an ID distinct from the base item ID.");
                iconIds.Add(icon.id);
            }
            return new ItemTemplate(iconIds, essenceSaleValue, levelScaling, tiers);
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
            public List<ItemAffixEntry> positiveEffects = new List<ItemAffixEntry>();
            [Min(0)] public int negativeCount;
            public List<ItemAffixEntry> negativeEffects = new List<ItemAffixEntry>();

            public ItemTierDefinition CreateDefinition() => new ItemTierDefinition(rarity,
                CreatePool(positiveCount, positiveEffects), CreatePool(negativeCount, negativeEffects), saleMultiplier,
                rankModifier);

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
