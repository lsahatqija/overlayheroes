using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using OverlayHeroes.Combat;

namespace OverlayHeroes.Runtime
{
    public enum AbilityTargetSide { Self, Allies, Enemies, Any }
    public enum AbilityTargetStatePreference
    {
        None,
        Random,
        HighestHealth,
        LowestHealth,
        NoStatusEffect,
        HighestStamina,
        LowestStamina,
        Poisoned,
        Frozen,
        Cursed,
        Bleeding
    }

    [Serializable]
    public sealed class AbilityTargetingDefinition
    {
        public AbilityTargetSide side = AbilityTargetSide.Enemies;
        public bool position1 = true;
        public bool position2;
        public bool position3;
        public bool position4;
        public AbilityTargetStatePreference statePreference;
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
            if (ability == null || ability.Owner == null || !ability.Owner.IsAlive)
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
            if (ownerState == null)
                return;
            foreach (Actor target in targets)
            {
                if (ability.damage.enabled)
                {
                    float amount = Scale(ability.damage.amount, owner, ability.damage.scalingAttribute,
                        ability.damage.scalingPerAttribute);
                    if (ability.damage.scaleWithAttackDamage)
                        amount *= ownerState.GetStat(CombatStat.AttackDamage);
                    CombatEvents.ApplyDamage(new DamageInfo(owner, target, amount,
                        ability.damage.canCritical ? ownerState.CriticalChance : 0f,
                        ownerState.CriticalMultiplier, ability.damage.type, ability.damage.canBeDodged));
                }

                if (ability.healing.enabled)
                {
                    float amount = Scale(ability.healing.amount, owner, ability.healing.scalingAttribute,
                        ability.healing.scalingPerAttribute);
                    CombatEvents.ApplyHealing(new HealInfo(owner, target, amount,
                        ability.healing.canCritical ? ownerState.CriticalChance : 0f,
                        ownerState.CriticalMultiplier, ability.healing.canBeDodged));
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

            candidates = candidates.Where(candidate => IsAllowed(ability, candidate) && MatchesPosition(ability, candidate))
                .Distinct().ToList();
            switch (ability.targeting.statePreference)
            {
                case AbilityTargetStatePreference.Random:
                    for (int i = candidates.Count - 1; i > 0; i--)
                    {
                        int index = UnityEngine.Random.Range(0, i + 1);
                        Actor temp = candidates[i]; candidates[i] = candidates[index]; candidates[index] = temp;
                    }
                    break;
                case AbilityTargetStatePreference.LowestHealth:
                    candidates = candidates.OrderBy(candidate => candidate.HealthPercentage()).ToList();
                    break;
                case AbilityTargetStatePreference.HighestHealth:
                    candidates = candidates.OrderByDescending(candidate => candidate.HealthPercentage()).ToList();
                    break;
                case AbilityTargetStatePreference.NoStatusEffect:
                    candidates = candidates.OrderBy(HasStatusEffect).ToList();
                    break;
                case AbilityTargetStatePreference.LowestStamina:
                    candidates = candidates.OrderBy(candidate => candidate.StaminaPercentage()).ToList();
                    break;
                case AbilityTargetStatePreference.HighestStamina:
                    candidates = candidates.OrderByDescending(candidate => candidate.StaminaPercentage()).ToList();
                    break;
                case AbilityTargetStatePreference.Poisoned:
                    candidates = OrderByStatus(candidates, StatusEffectType.Poison);
                    break;
                case AbilityTargetStatePreference.Frozen:
                    candidates = OrderByStatus(candidates, StatusEffectType.Freeze);
                    break;
                case AbilityTargetStatePreference.Cursed:
                    candidates = OrderByStatus(candidates, StatusEffectType.Curse);
                    break;
                case AbilityTargetStatePreference.Bleeding:
                    candidates = OrderByStatus(candidates, StatusEffectType.Bleed);
                    break;
            }

            if (candidates.Count > ability.targeting.maximumTargets)
                candidates.RemoveRange(ability.targeting.maximumTargets, candidates.Count - ability.targeting.maximumTargets);
            return candidates;
        }

        public static bool IsPositionSelected(AbilityTargetingDefinition targeting, int position)
        {
            if (!targeting.position1 && !targeting.position2 && !targeting.position3 && !targeting.position4)
                return position >= 1 && position <= 4;
            switch (position)
            {
                case 1: return targeting.position1;
                case 2: return targeting.position2;
                case 3: return targeting.position3;
                case 4: return targeting.position4;
                default: return false;
            }
        }

        private static bool MatchesPosition(Ability ability, Actor candidate)
        {
            if (ability.targeting.side == AbilityTargetSide.Self)
                return true;
            if (candidate.TryGetComponent(out AbilityTargetSlot slot))
                return IsPositionSelected(ability.targeting, slot.AdjacentPosition);
            int index = candidate is Hero
                ? candidate.m_HeroManager.GetHeroParty().IndexOf((Hero)candidate)
                : candidate is Enemy ? candidate.m_EnemyManager.GetEnemyList().IndexOf((Enemy)candidate) : -1;
            return IsPositionSelected(ability.targeting, index + 1);
        }

        private static bool HasStatusEffect(Actor candidate) =>
            candidate.TryGetComponent(out StatusEffectHandler handler) && handler.HasAnyActiveStatus;

        private static List<Actor> OrderByStatus(IEnumerable<Actor> candidates, StatusEffectType type) =>
            candidates.OrderByDescending(candidate =>
                candidate.TryGetComponent(out StatusEffectHandler handler) && handler.HasActiveStatus(type)).ToList();

        private static bool IsAllowed(Ability ability, Actor candidate)
        {
            if (candidate == null ||
                ability.targeting.side != AbilityTargetSide.Self &&
                ability.targeting.excludeOwner && candidate == ability.Owner)
                return false;
            CombatantState state = candidate.GetCombatantState();
            if (state == null)
                return false;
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
