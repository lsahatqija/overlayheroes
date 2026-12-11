using System.Linq;
using NUnit.Framework;
using OverlayHeroes.Combat;
using OverlayHeroes.Runtime;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class PureCombatRuntimeTests
    {
        [TestCase(0f, 10f, DamageOutcome.Hit)]
        [TestCase(1f, 10f, DamageOutcome.Dodge)]
        [TestCase(1f, 0f, DamageOutcome.Miss)]
        public void DamageIdentifiesDodgesSeparatelyFromMisses(float dodgeChance, float damage, DamageOutcome expected)
        {
            var stats = Stats(100f, 10f);
            stats.DodgeChance = dodgeChance;
            var target = new CombatantState("target", CombatFaction.Enemies, stats);
            var resolver = new CombatResolver(new SeededRandomSource(1), new ManualCombatClock());

            var result = resolver.Damage(new DamageRequest(null, target, damage, 0f, 1f, DamageType.Physical));

            Assert.That(result.Outcome, Is.EqualTo(expected));
        }

        [Test]
        public void FixedDamageBypassesCombatModifiersAndClampsToRemainingHealth()
        {
            var stats = Stats(100f, 10f);
            stats.DodgeChance = 1f;
            stats.PhysicalResistance = 100f;
            var target = new CombatantState("target", CombatFaction.Enemies, stats, 1.5f);
            var resolver = new CombatResolver(new SeededRandomSource(1), new ManualCombatClock());
            var request = new DamageRequest(null, target, 1f, 1f, 10f, DamageType.Physical, fixedAmount: true);

            var first = resolver.Damage(request);
            Assert.That(first.Amount, Is.EqualTo(1f));
            Assert.That(first.Critical, Is.False);
            Assert.That(first.Killed, Is.False);

            var last = resolver.Damage(request);
            Assert.That(last.Amount, Is.EqualTo(.5f));
            Assert.That(last.Killed, Is.True);
        }

        [TestCase(CombatActivity.Normal, 1f, .5f)]
        [TestCase(CombatActivity.Recovering, .5f, 1f)]
        [TestCase(CombatActivity.Resting, 1f, 2f)]
        [TestCase(CombatActivity.Ascending, 1f, 1f)]
        public void ActivityScalesBothResourcesAndRespectsModifiersAndCaps(
            CombatActivity activity, float healthMultiplier, float staminaMultiplier)
        {
            var stats = Stats(100f, 10f);
            stats.HealthRegeneration = 4f;
            stats.StaminaRegeneration = 6f;
            var state = new CombatantState("actor", CombatFaction.Heroes, stats, 50f, 50f);
            var resolver = new CombatResolver(new SeededRandomSource(1), new ManualCombatClock());
            using var modifier = state.Modifiers.Apply(new CombatModifier("status", CombatStat.StaminaRegeneration,
                ModifierOperation.Multiply, .5f, "status", ModifierStackingPolicy.Stack));

            resolver.Regenerate(state, 2f, activity);
            Assert.That(state.Health, Is.EqualTo(50f + 8f * healthMultiplier));
            Assert.That(state.Stamina, Is.EqualTo(50f + 6f * staminaMultiplier));

            resolver.Regenerate(state, 100f, activity);
            Assert.That(state.Health, Is.EqualTo(100f));
            Assert.That(state.Stamina, Is.EqualTo(100f));
            resolver.SpendStamina(state, 30f);
            state.Retire();
            resolver.Regenerate(state, 100f, activity);
            Assert.That(state.Stamina, Is.EqualTo(70f));
        }

        [Test]
        public void StaminaRefundClampsAndRetiredResourcesStayFrozen()
        {
            var stats = Stats(100f, 10f);
            stats.MaximumStamina = 50f;
            var state = new CombatantState("caster", CombatFaction.Heroes, stats, 100f, 48f);
            var resolver = new CombatResolver(new SeededRandomSource(1), new ManualCombatClock());

            resolver.RestoreStamina(state, 0f);
            Assert.That(state.Stamina, Is.EqualTo(48f));
            resolver.RestoreStamina(state, 10f);
            Assert.That(state.Stamina, Is.EqualTo(50f));

            resolver.SpendStamina(state, 10f);
            state.Retire();
            resolver.RestoreStamina(state, 10f);
            Assert.That(state.Stamina, Is.EqualTo(40f));
        }

        [Test]
        public void SeededHeadlessBattleProducesTheSameTrace()
        {
            string[] first = RunTrace(12345);
            string[] second = RunTrace(12345);

            Assert.That(second, Is.EqualTo(first));
            Assert.That(first, Is.Not.Empty);
            Assert.That(first.Any(line => line.Contains("|Death|")), Is.True);
        }

        [Test]
        public void ResolverOwnsRegenerationStaminaDeathAndTargetability()
        {
            var clock = new ManualCombatClock();
            var trace = new CombatTrace();
            var resolver = new CombatResolver(new SeededRandomSource(7), clock, trace);
            var stats = Stats(100f, 20f);
            stats.HealthRegeneration = 5f;
            stats.StaminaRegeneration = 10f;
            var target = new CombatantState("target", CombatFaction.Enemies, stats, 50f, 10f);
            var source = new CombatantState("source", CombatFaction.Heroes, Stats(100f, 200f));

            Assert.That(resolver.SpendStamina(target, 15f), Is.True);
            resolver.Regenerate(target, 2f);
            Assert.That(target.Health, Is.EqualTo(60f));
            Assert.That(target.Stamina, Is.EqualTo(10f));

            DamageResult result = resolver.Damage(new DamageRequest(
                source, target, 100f, 0f, 1f, DamageType.Physical, false));

            Assert.That(result.Killed, Is.True);
            Assert.That(target.IsAlive, Is.False);
            Assert.That(target.IsTargetable, Is.False);
        }

        [Test]
        public void CoreCombatAssemblyHasNoUnityEngineReference()
        {
            bool referencesUnity = typeof(CombatantState).Assembly.GetReferencedAssemblies()
                .Any(reference => reference.Name.StartsWith("UnityEngine"));
            Assert.That(referencesUnity, Is.False);
        }

        private static string[] RunTrace(int seed)
        {
            var clock = new ManualCombatClock();
            var trace = new CombatTrace();
            var resolver = new CombatResolver(new SeededRandomSource(seed), clock, trace);
            var battle = new BattleSimulator(resolver, clock);
            var hero = new CombatantState("hero", CombatFaction.Heroes, Stats(100f, 17f));
            var enemy = new CombatantState("enemy", CombatFaction.Enemies, Stats(85f, 13f));

            CombatantState winner = battle.RunDuel(hero, enemy);

            Assert.That(winner, Is.Not.Null);
            return trace.Entries.Select(entry => entry.ToString()).ToArray();
        }

        private static CombatStats Stats(float health, float damage) => new CombatStats
        {
            MaximumHealth = health,
            MaximumStamina = 100f,
            AttackDamage = damage,
            CriticalChance = .2f,
            CriticalMultiplier = 2f,
            DodgeChance = .1f,
            HealingEfficiency = 1f
        };
    }
}
