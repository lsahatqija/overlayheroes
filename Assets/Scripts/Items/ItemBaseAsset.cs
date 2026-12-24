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
        [SerializeField, Min(0)] private float levelScaling;
        [SerializeField] private List<ItemIconEntry> icons = new List<ItemIconEntry>();
        [SerializeField] private List<ItemTierAuthoring> rarityTiers = new List<ItemTierAuthoring>();

        public string ItemId => itemId;
        public string NameKey => nameKey;
        public Sprite Sprite => sprite;
        [Min(0)] public int essenceSaleValue = 10;
        public IReadOnlyList<CombatModifierDefinition> Modifiers => modifiers;

        public ItemBaseDefinition CreateDefinition() => new ItemBaseDefinition(itemId, nameKey,
            LoadoutAuthoring.CreateModifiers(itemId, modifiers), rarityTiers.Count == 0 ? null : CreateTemplate());

        public Sprite ResolveIcon(string iconId)
        {
            if (iconId == itemId) return sprite;
            foreach (ItemIconEntry icon in icons)
                if (icon != null && icon.id == iconId) return icon.sprite;
            return null;
        }

        private ItemTemplate CreateTemplate()
        {
            var iconIds = new List<string>();
            if (icons.Count == 0 && sprite != null) iconIds.Add(itemId);
            foreach (ItemIconEntry icon in icons)
            {
                if (icon == null || icon.sprite == null || icon.id == itemId)
                    throw new ArgumentException("Each icon entry needs a sprite and an ID distinct from the base item ID.");
                iconIds.Add(icon.id);
            }
            var tiers = new List<ItemTierDefinition>();
            foreach (ItemTierAuthoring tier in rarityTiers)
            {
                if (tier == null) throw new ArgumentException("Missing rarity tier.");
                tiers.Add(tier.CreateDefinition());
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
            [Min(0)] public float saleMultiplier = 1f;
            [Min(0)] public int positiveCount;
            public List<ItemEffectEntry> positiveEffects = new List<ItemEffectEntry>();
            [Min(0)] public int negativeCount;
            public List<ItemEffectEntry> negativeEffects = new List<ItemEffectEntry>();

            public ItemTierDefinition CreateDefinition() => new ItemTierDefinition(rarity,
                CreatePool(positiveCount, positiveEffects), CreatePool(negativeCount, negativeEffects), saleMultiplier);

            private static ItemEffectPool CreatePool(int count, List<ItemEffectEntry> entries)
            {
                var rolls = new List<ItemEffectRoll>();
                foreach (ItemEffectEntry entry in entries)
                {
                    if (entry == null || entry.affix == null || entry.tierModifiers.Contains(null))
                        throw new ArgumentException("Effect entries require an affix and valid tier modifiers.");
                    rolls.Add(entry.affix.CreateRoll(entry.tierModifiers, entry.weight));
                }
                return new ItemEffectPool(count, rolls);
            }
        }

        [Serializable]
        private sealed class ItemEffectEntry
        {
            public ItemAffixAsset affix;
            [Min(0)] public float weight = 1f;
            [Tooltip("Overrides the affix's modifier list for this rarity when populated.")]
            public List<CombatModifierDefinition> tierModifiers = new List<CombatModifierDefinition>();
        }
    }
}
