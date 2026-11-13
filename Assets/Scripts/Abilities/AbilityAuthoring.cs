using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using OverlayHeroes.Combat;

namespace OverlayHeroes.Runtime
{
    public enum AbilityTargetSide { Self, Allies, Enemies, Any }
    public enum AbilityTargetPreference { Frontmost, Backmost, Random, LowestHealth, HighestHealth, All }

    [Serializable]
    public sealed class AbilityTargetingDefinition
    {
        public AbilityTargetSide side = AbilityTargetSide.Enemies;
        public AbilityTargetPreference preference = AbilityTargetPreference.Frontmost;
        [Min(1)] public int maximumTargets = 1;
        public bool requireAlive = true;
        public bool requireTargetable = true;
        public bool excludeOwner = true;
        [Range(0f, 1f)] public float minimumHealthPercent;
        [Range(0f, 1f)] public float maximumHealthPercent = 1f;
    }

    [Serializable]
    public sealed class AbilityConditionDefinition
    {
        [Min(0)] public int minimumValidTargets = 1;
        [Range(0f, 1f)] public float minimumOwnerHealthPercent;
        [Range(0f, 1f)] public float maximumOwnerHealthPercent = 1f;
        [Range(0f, 1f)] public float minimumOwnerStaminaPercent;
    }

    [Serializable]
    public sealed class AbilityCostDefinition
    {
        [Min(0f)] public float stamina;
    }

    [Serializable]
    public sealed class AbilityCooldownDefinition
    {
        [Min(0f)] public float seconds = 1f;
    }

    [Serializable]
    public sealed class AbilityDamageDefinition
    {
        public bool enabled = true;
        [Min(0f)] public float amount = 10f;
        public DamageType type = DamageType.Physical;
        public bool scaleWithAttackDamage = true;
        public AttributeList scalingAttribute;
        public float scalingPerAttribute = .1f;
        public bool canCritical = true;
        public bool canBeDodged = true;
    }

    [Serializable]
    public sealed class AbilityHealingDefinition
    {
        public bool enabled;
        [Min(0f)] public float amount = 10f;
        public AttributeList scalingAttribute;
        public float scalingPerAttribute = .1f;
        public bool canCritical = true;
        public bool canBeDodged = true;
    }

    [Serializable]
    public sealed class AbilityStaminaEffectDefinition
    {
        public bool enabled;
        public float amount;
    }

    [Serializable]
    public sealed class AbilityStatusDefinition
    {
        public bool enabled;
        public StatusEffectType type;
        [Min(0f)] public float buildup;
        [Min(0f)] public float tickDamage;
        [Min(0.01f)] public float tickInterval = 1f;
        [Min(0.01f)] public float duration = 5f;
        [Range(0f, 1f)] public float diminishingDamageFactor = .5f;
    }

    [Serializable]
    public sealed class AbilityVfxDefinition
    {
        public GameObject prefab;
        public Vector3 offset = Vector3.up;
        [Min(0f)] public float lifetime = 2f;
    }

    public static class AuthoredAbilityExecutor
    {
        public static bool CanUse(Ability ability)
        {
            if (ability == null || ability.Owner == null)
                return false;
            AbilityConditionDefinition condition = ability.conditions;
            float health = ability.Owner.HealthPercentage();
            float stamina = ability.Owner.StaminaPercentage();
            if (health < condition.minimumOwnerHealthPercent || health > condition.maximumOwnerHealthPercent)
                return false;
            if (stamina < condition.minimumOwnerStaminaPercent ||
                ability.Owner.GetCombatantState().Stamina < ability.cost.stamina)
                return false;
            return SelectTargets(ability).Count >= condition.minimumValidTargets;
        }

        public static void Execute(Ability ability)
        {
            List<Actor> targets = SelectTargets(ability);
            if (targets.Count < ability.conditions.minimumValidTargets)
                return;

            Actor owner = ability.Owner;
            CombatantState ownerState = owner.GetCombatantState();
            foreach (Actor target in targets)
            {
                if (ability.damage.enabled)
                {
                    float amount = Scale(ability.damage.amount, owner, ability.damage.scalingAttribute,
                        ability.damage.scalingPerAttribute);
                    if (ability.damage.scaleWithAttackDamage)
                        amount *= ownerState.GetStat(CombatStat.AttackDamage);
                    CombatEvents.ApplyDamage(new DamageInfo(owner, target, amount,
                        ability.damage.canCritical ? ownerState.Stats.CriticalChance : 0f,
                        ownerState.Stats.CriticalMultiplier, ability.damage.type, ability.damage.canBeDodged));
                }

                if (ability.healing.enabled)
                {
                    float amount = Scale(ability.healing.amount, owner, ability.healing.scalingAttribute,
                        ability.healing.scalingPerAttribute);
                    CombatEvents.ApplyHealing(new HealInfo(owner, target, amount,
                        ability.healing.canCritical ? ownerState.Stats.CriticalChance : 0f,
                        ownerState.Stats.CriticalMultiplier, ability.healing.canBeDodged));
                }

                if (ability.staminaEffect.enabled)
                    target.ProcessStamina(ability.staminaEffect.amount);

                if (ability.status.enabled && ability.status.type != StatusEffectType.None)
                {
                    float alchemy = ownerState.GetStat(CombatStat.AlchemyEfficiency);
                    CombatEvents.ApplyStatus(new StatusEffectInfo(owner, target, ability.status.type,
                        ability.status.tickDamage, ability.status.duration, ability.status.tickInterval,
                        ability.status.buildup * alchemy, ability.status.diminishingDamageFactor));
                }
            }

            PlayCue(ability, targets);
        }

        public static List<Actor> SelectTargets(Ability ability)
        {
            Actor owner = ability.Owner;
            var candidates = new List<Actor>();
            switch (ability.targeting.side)
            {
                case AbilityTargetSide.Self:
                    candidates.Add(owner);
                    break;
                case AbilityTargetSide.Allies:
                    AddParty(owner, true, candidates);
                    break;
                case AbilityTargetSide.Enemies:
                    AddParty(owner, false, candidates);
                    break;
                case AbilityTargetSide.Any:
                    AddParty(owner, true, candidates);
                    AddParty(owner, false, candidates);
                    break;
            }

            candidates = candidates.Where(candidate => IsAllowed(ability, candidate)).Distinct().ToList();
            switch (ability.targeting.preference)
            {
                case AbilityTargetPreference.Backmost: candidates.Reverse(); break;
                case AbilityTargetPreference.Random:
                    for (int i = candidates.Count - 1; i > 0; i--)
                    {
                        int index = UnityEngine.Random.Range(0, i + 1);
                        Actor temp = candidates[i]; candidates[i] = candidates[index]; candidates[index] = temp;
                    }
                    break;
                case AbilityTargetPreference.LowestHealth:
                    candidates = candidates.OrderBy(candidate => candidate.HealthPercentage()).ToList();
                    break;
                case AbilityTargetPreference.HighestHealth:
                    candidates = candidates.OrderByDescending(candidate => candidate.HealthPercentage()).ToList();
                    break;
            }

            if (ability.targeting.preference != AbilityTargetPreference.All &&
                candidates.Count > ability.targeting.maximumTargets)
                candidates.RemoveRange(ability.targeting.maximumTargets, candidates.Count - ability.targeting.maximumTargets);
            return candidates;
        }

        private static bool IsAllowed(Ability ability, Actor candidate)
        {
            if (candidate == null ||
                ability.targeting.side != AbilityTargetSide.Self &&
                ability.targeting.excludeOwner && candidate == ability.Owner)
                return false;
            CombatantState state = candidate.GetCombatantState();
            if (ability.targeting.requireAlive && !state.IsAlive)
                return false;
            if (ability.targeting.requireTargetable && !state.IsTargetable)
                return false;
            float health = candidate.HealthPercentage();
            return health >= ability.targeting.minimumHealthPercent && health <= ability.targeting.maximumHealthPercent;
        }

        private static void AddParty(Actor owner, bool allies, ICollection<Actor> destination)
        {
            bool ownerIsHero = owner is Hero;
            bool heroes = allies == ownerIsHero;
            if (heroes)
            {
                foreach (Hero hero in owner.m_HeroManager.GetHeroParty()) destination.Add(hero);
            }
            else
            {
                foreach (Enemy enemy in owner.m_EnemyManager.GetEnemyList()) destination.Add(enemy);
            }
        }

        private static float Scale(float amount, Actor owner, AttributeList attribute, float factor) =>
            amount * (1f + AttributeValue(owner.GetAttributes(), attribute) * factor);

        private static int AttributeValue(Attributes attributes, AttributeList attribute)
        {
            if (attributes == null) return 0;
            switch (attribute)
            {
                case AttributeList.Vitality: return attributes.Vitality;
                case AttributeList.Strength: return attributes.Strength;
                case AttributeList.Dexterity: return attributes.Dexterity;
                case AttributeList.Intelligence: return attributes.Intelligence;
                case AttributeList.Faith: return attributes.Faith;
                case AttributeList.Endurance: return attributes.Endurance;
                case AttributeList.Willpower: return attributes.Willpower;
                case AttributeList.Constitution: return attributes.Constitution;
                case AttributeList.Luck: return attributes.Luck;
                default: return 0;
            }
        }

        private static void PlayCue(Ability ability, IEnumerable<Actor> targets)
        {
            if (ability.vfx.prefab == null) return;
            foreach (Actor target in targets)
            {
                GameObject cue = UnityEngine.Object.Instantiate(ability.vfx.prefab,
                    target.transform.position + ability.vfx.offset, Quaternion.identity);
                UnityEngine.Object.Destroy(cue, ability.vfx.lifetime);
            }
        }
    }
}
