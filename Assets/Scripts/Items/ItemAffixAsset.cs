using System.Collections.Generic;
using OverlayHeroes.Loadouts;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    [CreateAssetMenu(fileName = "New Item Affix", menuName = "Items/Affix Definition")]
    public sealed class ItemAffixAsset : ScriptableObject
    {
        [SerializeField] private string affixId;
        [SerializeField] private string nameKey;
        [SerializeField] private ItemAffixKind kind;
        [SerializeField] private List<CombatModifierDefinition> modifiers = new List<CombatModifierDefinition>();

        public string AffixId => affixId;
        public string NameKey => nameKey;
        public ItemAffixKind Kind => kind;
        public IReadOnlyList<CombatModifierDefinition> Modifiers => modifiers;

        public ItemAffixDefinition CreateDefinition() => new ItemAffixDefinition(affixId, nameKey, kind,
            LoadoutAuthoring.CreateModifiers(affixId, modifiers));
    }
}
