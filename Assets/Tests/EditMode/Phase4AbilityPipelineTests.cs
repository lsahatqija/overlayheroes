using NUnit.Framework;
using OverlayHeroes.Combat;
using OverlayHeroes.Runtime;
using UnityEditor;
using UnityEngine;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class Phase4AbilityPipelineTests
    {
        [TestCase("r", "HitRed")]
        [TestCase("g", "HitGreenBlue")]
        [TestCase("b", "HitGreenBlue")]
        public void CodeHitFlashMatchesAuthoredRgbCurve(string channel, string field)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                "Assets/Resources/Animations/Characters/Damaged-Red.anim");
            Assert.That(clip, Is.Not.Null);
            var binding = EditorCurveBinding.FloatCurve("Sprite", typeof(SpriteRenderer), $"m_Color.{channel}");
            AnimationCurve authored = AnimationUtility.GetEditorCurve(clip, binding);
            Assert.That(authored, Is.Not.Null);

            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
            var code = (AnimationCurve)typeof(ActorPresentation).GetField(field, flags).GetValue(null);
            for (int sample = 0; sample <= 100; sample++)
            {
                float time = clip.length * sample / 100;
                Assert.That(code.Evaluate(time), Is.EqualTo(authored.Evaluate(time)).Within(.00001f),
                    $"Channel {channel} at {time:F4}s");
            }
        }

        [TestCase(.901f, ActorHealthState.Healthy)]
        [TestCase(.90f, ActorHealthState.Normal)]
        [TestCase(.50f, ActorHealthState.Normal)]
        [TestCase(.499f, ActorHealthState.Unhealthy)]
        [TestCase(.20f, ActorHealthState.Unhealthy)]
        [TestCase(.199f, ActorHealthState.Critical)]
        public void ActorHealthStateUsesStrictThresholds(float health, ActorHealthState expected) =>
            Assert.That(AuthoredAbilityExecutor.ClassifyHealth(health), Is.EqualTo(expected));

        [TestCase("Enemy/Area Hit", 1, 1)]
        [TestCase("Enemy/Assassinate", 1, 1)]
        [TestCase("Enemy/Bullseye", 1, 1)]
        [TestCase("Enemy/Melee Cleave", 2, 1)]
        [TestCase("Enemy/Melee Strike", 1, 1)]
        [TestCase("Enemy/Nuke", 4, 1)]
        [TestCase("Enemy/Ranged Hit", 1, 1)]
        [TestCase("Hero/Bard/Bard-DirgeOfDissonance", 4, 2)]
        [TestCase("Hero/Bard/Bard-AriaOfValor", 4, 1, AbilityTargetSide.Allies, AbilityAnimation.Ability)]
        [TestCase("Hero/Bard/Bard-Quillshot", 1, 1, AbilityTargetSide.Enemies, AbilityAnimation.Ultimate)]
        [TestCase("Hero/Herald/Herald-ScytheCleave", 2, 1)]
        [TestCase("Hero/Herald/Herald-SoulHarvest", 4, 2, AbilityTargetSide.Enemies, AbilityAnimation.Ultimate)]
        [TestCase("Hero/Herald/Herald-SoulClaim", 1, 1, AbilityTargetSide.Enemies, AbilityAnimation.Ability)]
        [TestCase("Hero/Knight/Knight-MeleeStrike", 1, 1, AbilityTargetSide.Enemies, AbilityAnimation.Ability)]
        [TestCase("Hero/Knight/Knight-Shield Bash", 2, 2)]
        [TestCase("Hero/Cleric/Cleric-Holy Strike", 1, 1)]
        [TestCase("Hero/Cleric/Cleric-Healing Spell", 1, 1, AbilityTargetSide.Allies, AbilityAnimation.Ability)]
        [TestCase("Hero/Ranger/Ranger-ArrowVolley", 3, 1, AbilityTargetSide.Enemies, AbilityAnimation.Ability)]
        [TestCase("Hero/Ranger/Ranger-Heartpiercer", 1, 1)]
        [TestCase("Hero/Ranger/Ranger-SpiritDraught", 1, 1, AbilityTargetSide.Allies, AbilityAnimation.Ultimate)]
        [TestCase("Hero/Rogue/Rogue-Back Stab", 1, 1, AbilityTargetSide.Enemies, AbilityAnimation.Ability)]
        [TestCase("Hero/Rogue/Rogue-Knife Throw", 1, 1)]
        [TestCase("Hero/Sorceress/Sorceress-Magic Arrow", 1, 1)]
        [TestCase("Hero/Sorceress/Sorceress-Magic Blast", 1, 1, AbilityTargetSide.Enemies, AbilityAnimation.Ability)]
        [TestCase("Hero/Sorceress/Sorceress-Target Curse", 1, 1, AbilityTargetSide.Enemies, AbilityAnimation.Ultimate)]
        [TestCase("Hero/Warden/Warden-BlastCharge", 3, 2, AbilityTargetSide.Enemies, AbilityAnimation.Ability)]
        [TestCase("Hero/Warden/Warden-PickSwing", 2, 1)]
        public void MigratedAssetLoadsAsAuthoredAbility(string path, int maximumTargets, int minimumTargets,
            AbilityTargetSide side = AbilityTargetSide.Enemies, AbilityAnimation animation = AbilityAnimation.Attack)
        {
            var ability = AssetDatabase.LoadAssetAtPath<Ability>($"Assets/Resources/Abilities/{path}.asset");

            Assert.That(ability, Is.Not.Null);
            Assert.That(ability, Is.TypeOf<Ability>());
            Assert.That(ability.ValidateAuthoredDefinition(), Is.Empty);
            Assert.That(ability.animation, Is.EqualTo(animation));
            Assert.That(ability.targeting.side, Is.EqualTo(side));
            Assert.That(ability.targeting.maximumTargets, Is.EqualTo(maximumTargets));
            Assert.That(ability.conditions.minimumValidTargets, Is.EqualTo(minimumTargets));
            Assert.That(ability.cost.requireFullStamina, Is.False);
            Assert.That(ability.StaminaCost, Is.Positive);
            Assert.That(ability.CooldownSeconds, Is.Positive);
        }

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

            Assert.That(ability.ValidateAuthoredDefinition(), Is.Empty);
            ability.animation = (AbilityAnimation)99;
            Assert.That(ability.ValidateAuthoredDefinition(), Does.Contain("Unknown ability animation slot 99."));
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
