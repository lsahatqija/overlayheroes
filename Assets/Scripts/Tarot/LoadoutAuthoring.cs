using System;
using System.Collections.Generic;
using OverlayHeroes.Combat;
using OverlayHeroes.Loadouts;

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

}
