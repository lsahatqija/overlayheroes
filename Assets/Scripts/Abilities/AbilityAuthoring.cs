using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using OverlayHeroes.Combat;

namespace OverlayHeroes.Runtime
{
    public enum AbilityTargetSide { Self, Allies, Enemies, Any }
    [Flags]
    public enum ActorHealthState
    {
        None = 0,
        Healthy = 1,
        Normal = 2,
        Unhealthy = 4,
        Critical = 8
    }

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
        Bleeding,
        LastInRoster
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
        [Min(0), Tooltip("Additional consecutive allies of each selected target. Starts behind the target and fills toward the front at the end of a roster.")]
        public int affectedNeighbors;
        [Tooltip("Also affects the actor immediately behind each selected target at half strength.")]
        public bool piercing;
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
        public bool requireAboveMinimumOwnerStamina;
        [Tooltip("Allowed health states for primary targets. Use None to allow any state.")]
        public ActorHealthState targetHealthStates;
        [Tooltip("At least one living ally, including the caster, must match. Use None to skip this condition.")]
        public ActorHealthState requiredAllyHealthStates;
    }

    [Serializable]
    public sealed class AbilityCostDefinition
    {
        [Min(0f)] public float stamina;
        [Tooltip("Require the full cost before casting. Otherwise a cast may spend the remaining stamina and trigger recovery.")]
        public bool requireFullStamina = true;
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
        public bool canCritical = true;
        public bool canBeDodged = true;
        [Range(0f, 1f)] public float bonusBelowTargetHealthPercent;
        [Min(1f)] public float lowHealthMultiplier = 1f;
    }

    [Serializable]
    public sealed class AbilityHealingDefinition
    {
        public bool enabled;
        [Min(0f)] public float amount = 10f;
        public bool canCritical = true;
        public bool canBeDodged = true;
    }

    [Serializable]
    public sealed class AbilityStaminaEffectDefinition
    {
        public bool enabled;
        public float amount;
        public bool scaleWithAbility;
    }

    [Serializable]
    public sealed class AbilityCasterRestorationDefinition
    {
        [Min(0f)] public float health;
        [Min(0f)] public float stamina;
        [Range(0f, 1f), Tooltip("Fraction of actual damage and healing applied by this cast that restores caster health.")]
        public float healthFromDamage;
        [Range(0f, 1f), Tooltip("Fraction of actual damage and healing applied by this cast that restores caster stamina.")]
        public float staminaFromDamage;

        internal bool HasEffect => health > 0f || stamina > 0f || healthFromDamage > 0f || staminaFromDamage > 0f;
    }

    [Serializable]
    public sealed class AbilityStatusDefinition
    {
        public bool enabled;
        public StatusEffectType type;
        [Min(0f)] public float buildup;
        public bool scaleBuildupWithAbility = true;
        [Min(0f), Tooltip("For Bleed, this is a percentage of current HP per tick and does not scale with ability power.")]
        public float tickDamage;
        [Min(0.01f)] public float tickInterval = 1f;
        [Min(0.01f)] public float duration = 20f;
        [Min(1f), Tooltip("Divides each additional stack's damage contribution by this value. Freeze replaces its active stack.")]
        public float diminishingDamageFactor = StatusEffectInfo.DefaultDiminishingDamageFactor;
    }

    [Serializable]
    public sealed class AbilityTimedModifierDefinition
    {
        public CombatStat stat;
        public ModifierOperation operation = ModifierOperation.Multiply;
        [Tooltip("Multiply uses a factor, such as 1.5 for a 50% bonus or 0.75 for a 25% reduction.")]
        public float value = 1f;
    }

    [Serializable]
    public sealed class AbilityTimedModifiers
    {
        public bool enabled;
        [Min(.01f)] public float duration = 5f;
        [Tooltip("Reapplying the same group refreshes it. Leave blank to use the ability name.")]
        public string refreshGroup;
        public List<AbilityTimedModifierDefinition> modifiers = new List<AbilityTimedModifierDefinition>();

        internal string Describe()
        {
            if (!enabled)
                return "";

            var effects = modifiers.GroupBy(modifier => (modifier.operation, modifier.value)).Select(group =>
            {
                var (operation, value) = group.Key;
                string amount = operation switch
                {
                    ModifierOperation.Add => value.ToString("+0.##;-0.##;0"),
                    ModifierOperation.Multiply => (value - 1f).ToString("+0%;-0%;0%"),
                    _ => $"= {value:0.##}"
                };
                return $"{string.Join(", ", group.Select(modifier => StatName(modifier.stat)))} {amount}";
            });
            return $"{string.Join("; ", effects)} for {duration:0.#} s";
        }

        private static string StatName(CombatStat stat) => stat switch
        {
            CombatStat.DodgeChance => "Dodge",
            CombatStat.ArcaneResistance => "Arcane resist.",
            CombatStat.HolyResistance => "Miracle resist.",
            CombatStat.FreezeResistance => "Freeze resist.",
            CombatStat.CurseResistance => "Curse resist.",
            _ => stat.ToString()
        };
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
        public static ActorHealthState ClassifyHealth(float health)
        {
            if (health < .10f) return ActorHealthState.Critical;
            if (health < .50f) return ActorHealthState.Unhealthy;
            return health > .90f ? ActorHealthState.Healthy : ActorHealthState.Normal;
        }

        internal static bool MeetsOwnerConditions(Ability ability)
        {
            if (ability == null || ability.Owner == null || !ability.Owner.IsAlive)
                return false;
            AbilityConditionDefinition condition = ability.conditions;
            float health = ability.Owner.HealthPercentage();
            float stamina = ability.Owner.StaminaPercentage();
            if (health < condition.minimumOwnerHealthPercent || health > condition.maximumOwnerHealthPercent)
                return false;
            if (stamina < condition.minimumOwnerStaminaPercent ||
                (condition.requireAboveMinimumOwnerStamina && stamina <= condition.minimumOwnerStaminaPercent) ||
                (ability.cost.requireFullStamina && ability.Owner.GetCombatantState().Stamina < ability.cost.stamina))
                return false;
            if (condition.requiredAllyHealthStates == ActorHealthState.None)
                return true;

            var allies = new List<Actor>();
            AddParty(ability.Owner, true, allies);
            return allies.Any(ally => Ability.IsValidTarget(ally) &&
                (condition.requiredAllyHealthStates & ally.HealthState) != 0);
        }

        internal static void Execute(Ability ability, List<Actor> targets, Dictionary<Actor, Actor> piercingSources)
        {
            Actor owner = ability.Owner;
            CombatantState ownerState = owner.GetCombatantState();
            if (ownerState == null)
                return;
            float appliedHealthEffects = 0f;
            var damageMultipliers = new Dictionary<Actor, float>();
            if (ability.damage.enabled && ability.damage.bonusBelowTargetHealthPercent > 0f)
                foreach (Actor target in targets)
                    if (target.HealthPercentage() < ability.damage.bonusBelowTargetHealthPercent)
                        damageMultipliers[target] = ability.damage.lowHealthMultiplier;

            foreach (Actor target in targets)
            {
                Actor source = null;
                bool pierced = piercingSources != null && piercingSources.TryGetValue(target, out source);
                float strength = pierced ? .5f : 1f;
                if (ability.damage.enabled)
                {
                    float multiplier = damageMultipliers.TryGetValue(pierced ? source : target, out float bonus) ? bonus : 1f;
                    float amount = ability.ScaleDirectDamage(ability.damage.amount) * strength * multiplier;
                    appliedHealthEffects += CombatCommands.ApplyDamage(new DamageInfo(owner, target, amount,
                        ability.damage.canCritical ? ownerState.CriticalChance : 0f,
                        ownerState.CriticalMultiplier, ability.damage.type, ability.damage.canBeDodged) { Ability = ability });
                }

                if (ability.healing.enabled)
                {
                    float amount = ability.ScaleAmount(ability.healing.amount) * strength;
                    appliedHealthEffects += CombatCommands.ApplyHealing(new HealInfo(owner, target, amount,
                        ability.healing.canCritical ? ownerState.CriticalChance : 0f,
                        ownerState.CriticalMultiplier, ability.healing.canBeDodged));
                }

                if (ability.staminaEffect.enabled)
                    target.ProcessStamina(strength * (ability.staminaEffect.scaleWithAbility
                        ? ability.ScaleAmount(ability.staminaEffect.amount)
                        : ability.staminaEffect.amount));

                if (ability.status.enabled && ability.status.type != StatusEffectType.None)
                {
                    float power = ability.ScaleAmount(1f) * strength;
                    float buildup = ability.status.buildup * (ability.status.scaleBuildupWithAbility ? power : strength);
                    float tickDamage = ability.status.type == StatusEffectType.Bleed
                        ? ability.status.tickDamage : ability.status.tickDamage * power;
                    CombatCommands.ApplyStatus(new StatusEffectInfo(owner, target, ability.status.type,
                        tickDamage, ability.status.duration * strength,
                        ability.status.tickInterval * strength,
                        buildup, ability.status.diminishingDamageFactor) { LogAbility = new LogAbility(ability) });
                }

                if (ability.timedModifiers.enabled)
                {
                    string group = string.IsNullOrWhiteSpace(ability.timedModifiers.refreshGroup)
                        ? ability.abilityName : ability.timedModifiers.refreshGroup;
                    CombatCommands.ApplyBuff(new BuffInfo(owner, target, group, ability.timedModifiers, strength));
                }
            }

            AbilityCasterRestorationDefinition restoration = ability.casterRestoration;
            if (restoration.HasEffect)
                owner.RestoreCastResources(restoration.health + appliedHealthEffects * restoration.healthFromDamage,
                    restoration.stamina + appliedHealthEffects * restoration.staminaFromDamage);

            PlayCue(ability, targets);
        }

        internal static List<Actor> SelectTargets(Ability ability, Dictionary<Actor, Actor> piercingSources)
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
                case AbilityTargetStatePreference.LastInRoster:
                    candidates.Reverse();
                    break;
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

            if (ability.targeting.affectedNeighbors > 0 || ability.targeting.piercing)
                ExpandTargets(ability, candidates, piercingSources);
            return candidates;
        }

        private static void ExpandTargets(Ability ability, List<Actor> targets, Dictionary<Actor, Actor> piercingSources)
        {
            Actor[] primaryTargets = targets.ToArray();
            foreach (Actor primary in primaryTargets)
            {
                var roster = new List<Actor>();
                AddParty(ability.Owner, (primary is Hero) == (ability.Owner is Hero), roster);
                int index = roster.IndexOf(primary);
                if (index < 0)
                    continue;

                int count = Mathf.Min(ability.targeting.affectedNeighbors, roster.Count - 1);
                int start = Mathf.Min(index, roster.Count - count - 1);
                for (int i = start; i <= start + count; i++)
                {
                    Actor neighbor = roster[i];
                    if (CanInclude(ability, neighbor) && !targets.Contains(neighbor))
                        targets.Add(neighbor);
                }

                if (ability.targeting.piercing && index + 1 < roster.Count)
                {
                    Actor neighbor = roster[index + 1];
                    if (CanInclude(ability, neighbor))
                        piercingSources.TryAdd(neighbor, primary);
                }
            }

            if (piercingSources == null)
                return;

            foreach (Actor primaryOrNeighbor in targets)
                piercingSources.Remove(primaryOrNeighbor);
            targets.AddRange(piercingSources.Keys);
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
                ? candidate.m_HeroManager.IndexOf((Hero)candidate)
                : candidate is Enemy ? candidate.m_EnemyManager.IndexOf((Enemy)candidate) : -1;
            return IsPositionSelected(ability.targeting, index + 1);
        }

        private static bool HasStatusEffect(Actor candidate) =>
            candidate.TryGetComponent(out StatusEffectHandler handler) && handler.HasAnyActiveStatus;

        private static List<Actor> OrderByStatus(IEnumerable<Actor> candidates, StatusEffectType type) =>
            candidates.OrderByDescending(candidate =>
                candidate.TryGetComponent(out StatusEffectHandler handler) && handler.HasActiveStatus(type)).ToList();

        private static bool IsAllowed(Ability ability, Actor candidate)
        {
            if (!CanInclude(ability, candidate))
                return false;
            ActorHealthState allowed = ability.conditions.targetHealthStates;
            if (allowed != ActorHealthState.None && (allowed & candidate.HealthState) == 0)
                return false;
            float health = candidate.HealthPercentage();
            return health >= ability.targeting.minimumHealthPercent && health <= ability.targeting.maximumHealthPercent;
        }

        private static bool CanInclude(Ability ability, Actor candidate) =>
            Ability.IsValidTarget(candidate) && (ability.targeting.side == AbilityTargetSide.Self ||
                !ability.targeting.excludeOwner || candidate != ability.Owner);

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
