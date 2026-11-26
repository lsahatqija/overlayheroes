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

        public string ItemId => itemId;
        public string NameKey => nameKey;
        public Sprite Sprite => sprite;
        [Min(0)] public int essenceSaleValue = 10;
        public IReadOnlyList<CombatModifierDefinition> Modifiers => modifiers;

        public ItemBaseDefinition CreateDefinition() => new ItemBaseDefinition(itemId, nameKey,
            LoadoutAuthoring.CreateModifiers(itemId, modifiers));
    }
}
