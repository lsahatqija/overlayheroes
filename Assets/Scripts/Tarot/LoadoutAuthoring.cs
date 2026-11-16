using System;
using System.Collections.Generic;
using OverlayHeroes.Combat;
using OverlayHeroes.Loadouts;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    [Serializable]
    public sealed class CombatModifierDefinition
    {
        public CombatStat stat;
        public ModifierOperation operation;
        public float value;
        public string stackingGroup;
        public ModifierStackingPolicy stackingPolicy;

        public CombatModifier Create(string sourceId) => new CombatModifier(sourceId, stat, operation,
            value, stackingGroup, stackingPolicy);
    }

    public static class LoadoutAuthoring
    {
        public static EffectDefinition Create(string id, string localizationKey, EffectActivation activation,
            IReadOnlyList<CombatModifierDefinition> authoredModifiers, float cooldownSeconds, int charges)
        {
            var modifiers = new List<CombatModifier>();
            if (authoredModifiers != null)
                foreach (CombatModifierDefinition modifier in authoredModifiers)
                    if (modifier != null) modifiers.Add(modifier.Create(id));
            return new EffectDefinition(id, localizationKey, activation, modifiers, cooldownSeconds, charges);
        }

        public static IReadOnlyList<CombatModifier> CreateModifiers(string sourceId,
            IReadOnlyList<CombatModifierDefinition> authoredModifiers)
        {
            var modifiers = new List<CombatModifier>();
            if (authoredModifiers != null)
                foreach (CombatModifierDefinition modifier in authoredModifiers)
                    if (modifier != null) modifiers.Add(modifier.Create(sourceId));
            return modifiers;
        }
    }

    [CreateAssetMenu(fileName = "New Item Base", menuName = "Items/Base Definition")]
    public sealed class ItemBaseAsset : ScriptableObject
    {
        public string itemId;
        public string nameKey;
        public Sprite sprite;
        public List<CombatModifierDefinition> modifiers = new List<CombatModifierDefinition>();
        public ItemBaseDefinition CreateDefinition() => new ItemBaseDefinition(itemId, nameKey,
            LoadoutAuthoring.CreateModifiers(itemId, modifiers));
    }

    [CreateAssetMenu(fileName = "New Item Affix", menuName = "Items/Affix Definition")]
    public sealed class ItemAffixAsset : ScriptableObject
    {
        public string affixId;
        public string nameKey;
        public ItemAffixKind kind;
        public List<CombatModifierDefinition> modifiers = new List<CombatModifierDefinition>();
        public ItemAffixDefinition CreateDefinition() => new ItemAffixDefinition(affixId, nameKey, kind,
            LoadoutAuthoring.CreateModifiers(affixId, modifiers));
    }

    [CreateAssetMenu(fileName = "Item Catalog", menuName = "Items/Generation Catalog")]
    public sealed class ItemCatalogAsset : ScriptableObject
    {
        public List<ItemBaseAsset> baseItems = new List<ItemBaseAsset>();
        public List<ItemAffixAsset> prefixes = new List<ItemAffixAsset>();
        public List<ItemAffixAsset> suffixes = new List<ItemAffixAsset>();

        public ItemCatalog CreateCatalog()
        {
            var bases = new List<ItemBaseDefinition>();
            var prefixDefinitions = new List<ItemAffixDefinition>();
            var suffixDefinitions = new List<ItemAffixDefinition>();
            foreach (ItemBaseAsset item in baseItems) if (item != null) bases.Add(item.CreateDefinition());
            foreach (ItemAffixAsset affix in prefixes) if (affix != null) prefixDefinitions.Add(affix.CreateDefinition());
            foreach (ItemAffixAsset affix in suffixes) if (affix != null) suffixDefinitions.Add(affix.CreateDefinition());
            return new ItemCatalog(bases, prefixDefinitions, suffixDefinitions);
        }
    }
}
