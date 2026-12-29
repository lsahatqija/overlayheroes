using System.Collections.Generic;
using System.Linq;
using OverlayHeroes.Loadouts;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    [CreateAssetMenu(fileName = "Item Catalog", menuName = "Items/Authoring Catalog")]
    public sealed class ItemCatalogAsset : ScriptableObject
    {
        [SerializeField] private List<ItemBaseAsset> baseItems = new List<ItemBaseAsset>();

        public IReadOnlyList<ItemBaseAsset> BaseItems => baseItems;
        internal IReadOnlyList<ItemBaseAsset> EnemyLootCandidates =>
            baseItems.Where(item => item == null || item.HeroSource == HeroClass.None).ToArray();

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
            foreach (ItemBaseAsset item in baseItems)
                if (item != null) bases.Add(item.CreateDefinition());
            return new ItemCatalog(bases, null, null);
        }
    }
}
