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
            ability.targeting.position1 = true;
            ability.targeting.statePreference = AbilityTargetStatePreference.LowestHealth;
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

        [Test]
        public void PositionalTargetingAllowsAnyCombinationOfTheFourSlots()
        {
            var targeting = new AbilityTargetingDefinition { position1 = false, position2 = true, position4 = true };

            Assert.That(AuthoredAbilityExecutor.IsPositionSelected(targeting, 1), Is.False);
            Assert.That(AuthoredAbilityExecutor.IsPositionSelected(targeting, 2), Is.True);
            Assert.That(AuthoredAbilityExecutor.IsPositionSelected(targeting, 3), Is.False);
            Assert.That(AuthoredAbilityExecutor.IsPositionSelected(targeting, 4), Is.True);
        }

        [Test]
        public void NoSelectedPositionMeansAllFourPositions()
        {
            var targeting = new AbilityTargetingDefinition { position1 = false };

            for (int position = 1; position <= 4; position++)
                Assert.That(AuthoredAbilityExecutor.IsPositionSelected(targeting, position), Is.True);
        }
    }
}
