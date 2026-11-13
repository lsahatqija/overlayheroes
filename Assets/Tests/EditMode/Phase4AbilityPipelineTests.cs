using System.Reflection;
using NUnit.Framework;
using OverlayHeroes.Combat;
using OverlayHeroes.Runtime;
using UnityEngine;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class Phase4AbilityPipelineTests
    {
        [Test]
        public void ModifierHandlesRestoreExactValuesAndReplaceByStackingGroup()
        {
            var state = new CombatantState("hero", CombatFaction.Heroes, new CombatStats { AttackDamage = 100f });
            var first = state.Modifiers.Apply(new CombatModifier("poison", CombatStat.AttackDamage,
                ModifierOperation.Multiply, .5f, "status:poison", ModifierStackingPolicy.Replace));
            var replacement = state.Modifiers.Apply(new CombatModifier("poison-refresh", CombatStat.AttackDamage,
                ModifierOperation.Multiply, .75f, "status:poison", ModifierStackingPolicy.Replace));

            Assert.That(state.GetStat(CombatStat.AttackDamage), Is.EqualTo(75f));
            first.Dispose();
            Assert.That(state.GetStat(CombatStat.AttackDamage), Is.EqualTo(75f));
            replacement.Dispose();
            Assert.That(state.GetStat(CombatStat.AttackDamage), Is.EqualTo(100f));
        }

        [Test]
        public void ConventionalAbilityCanBeDefinedWithoutSubclassing()
        {
            Ability ability = ScriptableObject.CreateInstance<Ability>();
            typeof(Ability).GetField("useAuthoredPipeline", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(ability, true);
            ability.abilityName = "Test Strike";
            ability.targeting.side = AbilityTargetSide.Enemies;
            ability.targeting.preference = AbilityTargetPreference.LowestHealth;
            ability.damage.enabled = true;
            ability.damage.amount = 12f;
            ability.damage.type = DamageType.Arcane;
            ability.status.enabled = true;
            ability.status.type = StatusEffectType.Curse;
            ability.status.buildup = 30f;
            ability.status.duration = 5f;
            ability.status.tickInterval = 1f;

            Assert.That(ability.ValidateAuthoredDefinition(), Is.Empty);
            Object.DestroyImmediate(ability);
        }
    }
}
