using System;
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
        [SerializeField] private EffectActivation activation;
        [SerializeField, Min(0)] private float cooldownSeconds;
        [SerializeField, Min(0)] private int charges;

        public string AffixId => affixId;
        public string NameKey => nameKey;
        public ItemAffixKind Kind => kind;
        public IReadOnlyList<CombatModifierDefinition> Modifiers => modifiers;

        public ItemAffixDefinition CreateDefinition() => new ItemAffixDefinition(affixId, nameKey, kind,
            LoadoutAuthoring.CreateModifiers(affixId, modifiers));

        public ItemEffectRoll CreateRoll(float weight)
        {
            if (modifiers.Contains(null))
                throw new ArgumentException($"Affix '{affixId}' contains a missing modifier.");
            return new ItemEffectRoll(kind, LoadoutAuthoring.Create(affixId, nameKey, activation,
                modifiers, cooldownSeconds, charges), weight);
        }
    }
}
