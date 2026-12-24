using System.Collections.Generic;
using OverlayHeroes.Loadouts;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    [CreateAssetMenu(fileName = "Item Catalog", menuName = "Items/Authoring Catalog")]
    public sealed class ItemCatalogAsset : ScriptableObject
    {
        [SerializeField] private List<ItemBaseAsset> baseItems = new List<ItemBaseAsset>();
        [SerializeField] private List<ItemAffixAsset> prefixes = new List<ItemAffixAsset>();
        [SerializeField] private List<ItemAffixAsset> suffixes = new List<ItemAffixAsset>();

        public IReadOnlyList<ItemBaseAsset> BaseItems => baseItems;
        public IReadOnlyList<ItemAffixAsset> Prefixes => prefixes;
        public IReadOnlyList<ItemAffixAsset> Suffixes => suffixes;

        public Sprite ResolveIcon(RolledItem item)
        {
            foreach (ItemBaseAsset itemBase in baseItems)
                if (itemBase != null && itemBase.ItemId == item.itemTypeId)
                    return itemBase.ResolveIcon(item.iconId);
            return null;
        }

        public ItemCatalog CreateCatalog()
        {
            var bases = new List<ItemBaseDefinition>();
            var prefixDefinitions = new List<ItemAffixDefinition>();
            var suffixDefinitions = new List<ItemAffixDefinition>();
            foreach (ItemBaseAsset item in baseItems)
                if (item != null) bases.Add(item.CreateDefinition());
            foreach (ItemAffixAsset affix in prefixes)
                if (affix != null) prefixDefinitions.Add(affix.CreateDefinition());
            foreach (ItemAffixAsset affix in suffixes)
                if (affix != null) suffixDefinitions.Add(affix.CreateDefinition());
            return new ItemCatalog(bases, prefixDefinitions, suffixDefinitions);
        }
    }
}
