using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using OverlayHeroes.Combat;
using OverlayHeroes.Phase0;
using UnityEngine;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class LegacyRuntimeCharacterizationTests
    {
        private readonly List<GameObject> createdObjects = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            EnsureLoggingService();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject createdObject in createdObjects.Where(item => item != null))
                UnityEngine.Object.DestroyImmediate(createdObject);
            createdObjects.Clear();
        }

        [Test]
        public void AuthoredContentHasNoStructuralValidationErrors()
        {
            IReadOnlyList<ValidationIssue> issues = OverlayHeroesContentValidator.ValidateAll();
            string errors = string.Join("\n", issues.Where(issue => issue.Severity == ValidationSeverity.Error));
            Assert.That(errors, Is.Empty, errors);
        }

        [Test]
        public void LevelActorStatsPreserveCurrentScalarFormula()
        {
            object baseStats = New("ActorStats");
            SetField(baseStats, "s_MaximumHealth", 100f);
            SetField(baseStats, "s_AttackDamage", 2f);
            SetField(baseStats, "s_DodgeChance", 0.05f);
            SetField(baseStats, "s_PhysicalResistance", 10f);

            object attributes = New("Attributes");
            SetField(attributes, "Vitality", 5);
            SetField(attributes, "Strength", 3);
            SetField(attributes, "Dexterity", 2);
            SetField(attributes, "Intelligence", 4);
            SetField(attributes, "Faith", 2);
            SetField(attributes, "Endurance", 3);
            SetField(attributes, "Willpower", 2);
            SetField(attributes, "Constitution", 4);
            SetField(attributes, "Luck", 3);

            MethodInfo method = RuntimeType("LevelUtils").GetMethod("LevelActorStats", BindingFlags.Public | BindingFlags.Static);
            object result = method.Invoke(null, new[] { baseStats, attributes, (object)10 });

            Assert.That(GetField<float>(result, "s_MaximumHealth"), Is.EqualTo(125f).Within(0.0001f));
            Assert.That(GetField<float>(result, "s_AttackDamage"), Is.EqualTo(2.3f).Within(0.0001f));
            Assert.That(GetField<float>(result, "s_DodgeChance"), Is.EqualTo(0.10f).Within(0.0001f));
            Assert.That(GetField<float>(result, "s_PhysicalResistance"), Is.EqualTo(10f));
        }

        [Test]
        public void PhysicalDamageUsesArmorCurve()
        {
            Component actor = CreateComponent("Actor", "Damage target");
            object stats = New("ActorStats");
            SetField(stats, "s_MaximumHealth", 100f);
            SetField(stats, "s_PhysicalResistance", 20f);
            SetField(stats, "s_DodgeChance", 0f);
            Invoke(actor, "ApplyBaseStats", stats);
            MarkCombatReady(actor);

            Type damageType = RuntimeType("DamageType");
            object physical = Enum.Parse(damageType, "Physical");
            object damage = Activator.CreateInstance(
                RuntimeType("DamageInfo"), actor, actor, 50f, 0f, 1f, physical, false);

            Invoke(actor, "TakeDamage", damage);

            Assert.That(CurrentHealth(actor), Is.EqualTo(58.33333f).Within(0.0001f));
        }

        [Test]
        public void TypedCombatCommandAppliesDamageToItsNamedTarget()
        {
            Component target = CreateActor("Typed damage target", 100f, 100f);
            Type damageType = RuntimeType("DamageType");
            object physical = Enum.Parse(damageType, "Physical");
            object damage = Activator.CreateInstance(
                RuntimeType("DamageInfo"), target, target, 25f, 0f, 1f, physical, false);

            RuntimeType("CombatCommands").GetMethod("ApplyDamage", BindingFlags.Public | BindingFlags.Static)
                .Invoke(null, new[] { damage });

            Assert.That(CurrentHealth(target), Is.EqualTo(75f));
        }

        [Test]
        public void HealingOnlyChangesTheNamedTargetAndIgnoresNullPayloads()
        {
            Component recipient = CreateActor("Heal recipient", 25f, 100f);
            Component bystander = CreateActor("Heal bystander", 25f, 100f);
            object heal = Activator.CreateInstance(RuntimeType("HealInfo"), recipient, recipient, 20f, 0f, 1f);

            Assert.DoesNotThrow(() => Invoke(bystander, "Heal", new object[] { null }));
            Invoke(bystander, "Heal", heal);
            Invoke(recipient, "Heal", heal);

            Assert.That(CurrentHealth(bystander), Is.EqualTo(25f));
            Assert.That(CurrentHealth(recipient), Is.EqualTo(45f));
        }

        [Test]
        public void PartyPositionLookupPreservesAuthoredListOrderAndBounds()
        {
            Component manager = CreateComponent("HeroManager", "Hero manager");
            Component front = CreateComponent("Hero", "Front hero");
            Component back = CreateComponent("Hero", "Back hero");
            Type heroType = RuntimeType("Hero");
            IList party = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(heroType));
            party.Add(front);
            party.Add(back);
            SetAutoProperty(manager, "party", party);
            SetAutoProperty(manager, "m_Party", party.GetType().GetMethod("AsReadOnly").Invoke(party, null));

            Assert.That(Invoke(manager, "GetHeroAtPosition", 0), Is.SameAs(front));
            Assert.That(Invoke(manager, "GetHeroAtPosition", 1), Is.SameAs(back));
            Assert.That(Invoke(manager, "GetHeroAtPosition", -1), Is.Null);
            Assert.That(Invoke(manager, "GetHeroAtPosition", 2), Is.Null);
        }

        [Test]
        public void StatusBuildupUsesMatchingResistanceRating()
        {
            GameObject host = CreateObject("Status host", false);
            Component actor = host.AddComponent(RuntimeType("Actor"));
            Component handler = host.AddComponent(RuntimeType("StatusEffectHandler"));
            object stats = New("ActorStats");
            SetField(stats, "s_ResistancePoison", 25f);
            SetField(stats, "s_MaximumHealth", 100f);
            Invoke(actor, "ApplyBaseStats", stats);
            MarkCombatReady(actor);
            SetField(handler, "self", actor);

            Type statusType = RuntimeType("StatusEffectType");
            object poison = Enum.Parse(statusType, "Poison");
            object effect = Activator.CreateInstance(
                RuntimeType("StatusEffectInfo"), actor, actor, poison, 1f, 5f, 1f, 40f);

            Invoke(handler, "ApplyMeter", effect);

            Assert.That((float)GetProperty(handler, "m_PoisonMeter"), Is.EqualTo(32f).Within(0.0001f));
        }

        [Test]
        public void EssenceSpendingNeverOverdrawsTheSharedPool()
        {
            Component economy = CreateComponent("EconomyManager", "Economy manager", false);
            object essence = GetProperty(economy, "Essence");
            var initial = new System.Numerics.BigInteger(100);
            var charge = new System.Numerics.BigInteger(40);
            SetActionStatValue(essence, initial);

            Assert.That(Invoke(economy, "TrySpendEssence", charge), Is.True);
            Assert.That(GetActionStatValue<System.Numerics.BigInteger>(essence), Is.EqualTo(initial - charge));

            Assert.That(Invoke(economy, "TrySpendEssence", initial), Is.False);
            Assert.That(GetActionStatValue<System.Numerics.BigInteger>(essence), Is.EqualTo(initial - charge));
        }

        [Test]
        public void ActorKeepsActiveModifierAndRejectsStatSnapshotWrites()
        {
            Component actor = CreateActor("Stat owner", 100f, 100f);
            var state = (CombatantState)Invoke(actor, "GetCombatantState");
            using (state.Modifiers.Apply(new CombatModifier("test", CombatStat.AttackDamage,
                       ModifierOperation.Add, 5f, "test", ModifierStackingPolicy.Stack)))
            {
                object stats = Invoke(actor, "GetCurrentStats");
                SetField(stats, "s_AttackDamage", 20f);
                Assert.That(state.GetStat(CombatStat.AttackDamage), Is.EqualTo(5f));

                Invoke(actor, "ApplyBaseStats", stats);
                Assert.That(Invoke(actor, "GetCombatantState"), Is.SameAs(state));
                Assert.That(state.GetStat(CombatStat.AttackDamage), Is.EqualTo(25f));
            }

            Assert.That(state.GetStat(CombatStat.AttackDamage), Is.EqualTo(20f));
        }

        [Test]
        public void AuthoredAbilitiesUseTheirSelectedPowerAndOptionalAttribute()
        {
            Component attacker = CreateActor("Attacker", 100f, 100f, "Hero");
            Component defender = CreateActor("Defender", 100f, 100f, "Enemy");
            Component enemyManager = CreateComponent("EnemyManager", "Enemy manager");
            IList enemies = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(RuntimeType("Enemy")));
            enemies.Add(defender);
            SetAutoProperty(enemyManager, "enemies", enemies);
            SetAutoProperty(enemyManager, "m_Enemies", enemies.GetType().GetMethod("AsReadOnly").Invoke(enemies, null));
            SetAutoProperty(attacker, "m_EnemyManager", enemyManager);
            SetAutoProperty(defender, "m_EnemyManager", enemyManager);
            SetField(attacker, "m_CurrentAttributes", New("Attributes"));

            var attack = ScriptableObject.CreateInstance<OverlayHeroes.Runtime.Ability>();
            var composed = ScriptableObject.CreateInstance<OverlayHeroes.Runtime.Ability>();
            try
            {
                attack.damage.amount = 10f;
                attack.scalingRank = OverlayHeroes.Runtime.AbilityScalingRank.None;
                composed.targeting.side = OverlayHeroes.Runtime.AbilityTargetSide.Enemies;
                composed.damage.enabled = true;
                composed.damage.amount = 10f;
                composed.power = OverlayHeroes.Runtime.AbilityPower.Arcane;
                composed.scalingAttribute = OverlayHeroes.Runtime.AttributeList.Strength;
                composed.scalingRank = OverlayHeroes.Runtime.AbilityScalingRank.A;
                Invoke(attack, "Initialize", attacker);
                Invoke(composed, "Initialize", attacker);

                using ((IDisposable)Invoke(attacker, "ApplyModifier", new CombatModifier("test", CombatStat.AttackDamage,
                           ModifierOperation.Add, 2f, "test", ModifierStackingPolicy.Stack)))
                using ((IDisposable)Invoke(attacker, "ApplyModifier", new CombatModifier("test", CombatStat.ArcanePower,
                           ModifierOperation.Add, 4f, "test", ModifierStackingPolicy.Stack)))
                {
                    object attackTargets = Invoke(attack, "LockTargets", new object[] { null });
                    Assert.That(attackTargets, Is.Not.Null);
                    Invoke(attack, "ResolveEffect", attackTargets, null);
                    Assert.That(CurrentHealth(defender), Is.EqualTo(76f).Within(.0001f));
                    object composedTargets = Invoke(composed, "LockTargets", new object[] { null });
                    Assert.That(composedTargets, Is.Not.Null);
                    Invoke(composed, "ResolveEffect", composedTargets, null);
                    Assert.That(CurrentHealth(defender), Is.EqualTo(14.56f).Within(.0001f));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(attack);
                UnityEngine.Object.DestroyImmediate(composed);
            }
        }

        [Test]
        public void AuthoredCasterRestorationUsesActualDamageAndCapsResources()
        {
            Component caster = CreateActor("Caster", 60f, 100f);
            Component first = CreateActor("First target", 5f, 100f);
            Component second = CreateActor("Second target", 10f, 100f);
            var casterState = (CombatantState)Invoke(caster, "GetCombatantState");
            casterState.UpdateBaseStatsAndResources(
                new CombatStats { MaximumHealth = 100f, MaximumStamina = 50f, AttackDamage = 1f }, 60f, 45f);
            var ability = ScriptableObject.CreateInstance<OverlayHeroes.Runtime.Ability>();
            try
            {
                Invoke(ability, "Initialize", caster);
                ability.damage.amount = 100f;
                ability.damage.canCritical = false;
                ability.damage.canBeDodged = false;
                ability.casterRestoration.health = 2f;
                ability.casterRestoration.healthFromDamage = .5f;
                ability.casterRestoration.staminaFromDamage = .5f;
                var targets = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(RuntimeType("Actor")));
                targets.Add(first);
                targets.Add(second);

                Invoke(ability, "ResolveEffect", targets, null);

                Assert.That(CurrentHealth(first), Is.Zero);
                Assert.That(CurrentHealth(second), Is.Zero);
                Assert.That(casterState.Health, Is.EqualTo(69.5f));
                Assert.That(casterState.Stamina, Is.EqualTo(50f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(ability);
            }
        }

        [Test]
        public void AuthoredCasterRestorationCountsEffectiveHealing()
        {
            Component caster = CreateActor("Caster", 60f, 100f);
            Component recipient = CreateActor("Recipient", 92f, 100f);
            var casterState = (CombatantState)Invoke(caster, "GetCombatantState");
            casterState.UpdateBaseStatsAndResources(
                new CombatStats { MaximumHealth = 100f, MaximumStamina = 50f, AttackDamage = 1f }, 60f, 20f);
            var ability = ScriptableObject.CreateInstance<OverlayHeroes.Runtime.Ability>();
            try
            {
                Invoke(ability, "Initialize", caster);
                ability.damage.enabled = false;
                ability.healing.enabled = true;
                ability.healing.amount = 20f;
                ability.healing.canCritical = false;
                ability.healing.canBeDodged = false;
                ability.casterRestoration.healthFromDamage = .5f;
                ability.casterRestoration.staminaFromDamage = .25f;
                var targets = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(RuntimeType("Actor")));
                targets.Add(recipient);

                Invoke(ability, "ResolveEffect", targets, null);

                Assert.That(CurrentHealth(recipient), Is.EqualTo(100f));
                Assert.That(casterState.Health, Is.EqualTo(64f));
                Assert.That(casterState.Stamina, Is.EqualTo(22f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(ability);
            }
        }

        private Component CreateActor(string name, float health, float maxHealth, string type = "Actor")
        {
            Component actor = CreateComponent(type, name);
            object stats = New("ActorStats");
            SetField(stats, "s_MaximumHealth", maxHealth);
            SetField(stats, "s_MiracleEfficiency", 1f);
            SetField(stats, "s_DodgeChance", 0f);
            Invoke(actor, "ApplyBaseStats", stats);
            MarkCombatReady(actor);
            if (health < maxHealth)
            {
                var state = (CombatantState)Invoke(actor, "GetCombatantState");
                var resolver = new CombatResolver(new SeededRandomSource(1), new ManualCombatClock());
                resolver.Damage(new DamageRequest(null, state, maxHealth - health, 0f, 1f,
                    OverlayHeroes.Runtime.DamageType.Physical, false));
            }
            return actor;
        }

        private static void MarkCombatReady(Component actor)
        {
            // EditMode has no actor intro or presentation lifecycle.
            SetAutoProperty(actor, "IsInitialized", true);
            SetField(actor, "introEndsAt", double.NegativeInfinity);
            SetField(actor, "m_CombatResolver", new CombatResolver(new SeededRandomSource(1), new ManualCombatClock()));
        }

        private float CurrentHealth(Component actor)
        {
            return ((CombatantState)Invoke(actor, "GetCombatantState")).Health;
        }

        private void EnsureLoggingService()
        {
            Type loggingType = RuntimeType("Logging");
            FieldInfo instance = loggingType.GetField("Instance", BindingFlags.Public | BindingFlags.Static);
            if (instance.GetValue(null) is UnityEngine.Object current && current != null)
                return;
            Component logging = CreateComponent("Logging", "Phase 0 logging");
            instance.SetValue(null, logging);
        }

        private Component CreateComponent(string typeName, string name, bool active = true)
        {
            GameObject gameObject = CreateObject(name, active);
            return gameObject.AddComponent(RuntimeType(typeName));
        }

        private GameObject CreateObject(string name, bool active)
        {
            var gameObject = new GameObject(name);
            gameObject.SetActive(active);
            createdObjects.Add(gameObject);
            return gameObject;
        }

        private static Type RuntimeType(string name)
        {
            string fullName = "OverlayHeroes.Runtime." + name;
            Type type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(fullName, false))
                .FirstOrDefault(candidate => candidate != null);
            Assert.That(type, Is.Not.Null, $"Runtime type '{name}' was not found.");
            return type;
        }

        private static object New(string typeName)
        {
            return Activator.CreateInstance(RuntimeType(typeName));
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = FindField(target.GetType(), name);
            Assert.That(field, Is.Not.Null, $"Field '{name}' was not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static T GetField<T>(object target, string name)
        {
            return (T)FindField(target.GetType(), name).GetValue(target);
        }

        private static FieldInfo FindField(Type type, string name)
        {
            while (type != null)
            {
                FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null)
                    return field;
                type = type.BaseType;
            }
            return null;
        }

        private static void SetAutoProperty(object target, string name, object value)
        {
            SetField(target, $"<{name}>k__BackingField", value);
        }

        private static object GetProperty(object target, string name)
        {
            PropertyInfo property = target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(property, Is.Not.Null, $"Property '{name}' was not found on {target.GetType().Name}.");
            return property.GetValue(target);
        }

        private static object Invoke(object target, string name, params object[] arguments)
        {
            MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, $"Method '{name}' was not found on {target.GetType().Name}.");
            try
            {
                return method.Invoke(target, arguments);
            }
            catch (TargetInvocationException exception)
            {
                throw exception.InnerException ?? exception;
            }
        }

        private static void SetActionStatValue(object actionStat, object value)
        {
            actionStat.GetType().GetProperty("Value").SetValue(actionStat, value);
        }

        private static T GetActionStatValue<T>(object actionStat)
        {
            return (T)actionStat.GetType().GetProperty("Value").GetValue(actionStat);
        }
    }
}
