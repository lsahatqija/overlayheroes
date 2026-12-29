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
        [SerializeField, HideInInspector] private string nameKey;
        [SerializeField, HideInInspector] private ItemAffixKind kind;
        [SerializeField] private string prefixName;
        [SerializeField, Tooltip("Enter the name fragment without 'of'.")] private string suffixName;
        [SerializeField] private List<CombatModifierDefinition> modifiers = new List<CombatModifierDefinition>();
        [SerializeField] private EffectActivation activation;
        [SerializeField, Min(0)] private float cooldownSeconds;
        [SerializeField, Min(0)] private int charges;

        public string AffixId => affixId;
        public IReadOnlyList<CombatModifierDefinition> Modifiers => modifiers;

        public ItemEffectRoll CreateRoll(float weight)
        {
            if (modifiers.Contains(null))
                throw new ArgumentException($"Affix '{affixId}' contains a missing modifier.");
            string effectName = string.IsNullOrWhiteSpace(prefixName) ? nameKey : prefixName;
            return new ItemEffectRoll(kind, LoadoutAuthoring.Create(affixId, effectName, activation,
                modifiers, cooldownSeconds, charges), weight, prefixName, suffixName);
        }
    }
}
