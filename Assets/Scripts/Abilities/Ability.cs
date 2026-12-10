using System.Linq;
using UnityEngine;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

public enum AbilityPower { Attack, Arcane, Holy, Alchemy }
public enum AbilityAnimation { Attack = 0, Ability = 1, Ultimate = 2 }
public enum AbilityScalingRank
{
    [InspectorName("-: 0")] None = 0,
    [InspectorName("D: 0.03")] D = 1,
    [InspectorName("C: 0.06")] C = 2,
    [InspectorName("B: 0.09")] B = 3,
    [InspectorName("A: 0.12")] A = 4
}

[CreateAssetMenu(fileName = "New Ability", menuName = "Ability/Composed Ability")]
public sealed class Ability : ScriptableObject
{
    public AbilityTargetingDefinition targeting = new AbilityTargetingDefinition();
    public AbilityConditionDefinition conditions = new AbilityConditionDefinition();
    public AbilityCostDefinition cost = new AbilityCostDefinition();
    public AbilityCooldownDefinition cooldownDefinition = new AbilityCooldownDefinition();
    public AbilityDamageDefinition damage = new AbilityDamageDefinition();
    public AbilityHealingDefinition healing = new AbilityHealingDefinition();
    public AbilityStaminaEffectDefinition staminaEffect = new AbilityStaminaEffectDefinition();
    public AbilityStatusDefinition status = new AbilityStatusDefinition();
    public AbilityTimedModifiers timedModifiers = new AbilityTimedModifiers();
    public AbilityCasterRestorationDefinition casterRestoration = new AbilityCasterRestorationDefinition();
    public AbilityVfxDefinition vfx = new AbilityVfxDefinition();

    public Actor Owner => owner;
    public float StaminaCost => cost.stamina;
    public float CooldownSeconds => cooldownDefinition.seconds;

    public string abilityName;
    public AbilityAnimation animation = AbilityAnimation.Attack;

    private Actor owner;

    public AbilityPower power = AbilityPower.Attack;

    internal float ScaleAmount(float amount) =>
        amount * (PowerMultiplier() + AttributeValue() * ScalingFactor);

    internal float ScaleDirectDamage(float amount)
    {
        const float startingBonus = .2f;
        const float decayLevels = 60f;
        float levelsGained = Mathf.Max(0, owner.currentLevel.Value - 1);
        return ScaleAmount(amount) * (1f + startingBonus * Mathf.Exp(-levelsGained / decayLevels));
    }

    private int AttributeValue() => scalingAttribute == AttributeList.None ? 0 : owner.GetAttributes()[scalingAttribute];

    internal float PowerMultiplier()
    {
        var stat = power switch
        {
            AbilityPower.Arcane => OverlayHeroes.Combat.CombatStat.ArcanePower,
            AbilityPower.Holy => OverlayHeroes.Combat.CombatStat.HolyPower,
            AbilityPower.Alchemy => OverlayHeroes.Combat.CombatStat.AlchemyEfficiency,
            _ => OverlayHeroes.Combat.CombatStat.AttackDamage
        };
        return Mathf.Max(0f, owner.CombatantState.GetStat(stat));
    }
    public AttributeList scalingAttribute;
    public AbilityScalingRank scalingRank = AbilityScalingRank.D;
    public float ScalingFactor => scalingRank switch
    {
        AbilityScalingRank.A => .12f,
        AbilityScalingRank.B => .09f,
        AbilityScalingRank.C => .06f,
        AbilityScalingRank.D => .03f,
        _ => 0f
    };

    public bool isUseable;

    public Sprite icon; // Icon for UI representation

    public void Initialize(Actor owner)
    {
        this.owner = owner;
        isUseable = true;
    }

    internal List<Actor> LockTargets(out Dictionary<Actor, Actor> piercingSources)
    {
        piercingSources = null;
        if (!isUseable || !AuthoredAbilityExecutor.MeetsOwnerConditions(this))
            return null;

        if (targeting.piercing)
            piercingSources = new Dictionary<Actor, Actor>();
        List<Actor> targets = AuthoredAbilityExecutor.SelectTargets(this, piercingSources);
        targets.RemoveAll(target => !IsValidTarget(target));
        int minimum = Mathf.Max(1, conditions.minimumValidTargets);
        return targets.Count >= minimum ? targets : null;
    }

    internal static bool IsValidTarget(Actor target)
    {
        if (target == null || !target.isActiveAndEnabled ||
            !target.IsTargetable)
            return false;

        return target switch
        {
            Hero hero => hero.m_HeroManager != null && hero.m_HeroManager.GetHeroParty()?.Contains(hero) == true,
            Enemy enemy => enemy.m_EnemyManager != null && enemy.m_EnemyManager.GetEnemyList()?.Contains(enemy) == true,
            _ => true
        };
    }

    internal void ResolveEffect(List<Actor> targets, Dictionary<Actor, Actor> piercingSources) =>
        AuthoredAbilityExecutor.Execute(this, targets, piercingSources);

    public IReadOnlyList<string> ValidateAuthoredDefinition()
    {
        var errors = new List<string>();
        if (!System.Enum.IsDefined(typeof(AbilityAnimation), animation))
            errors.Add($"Unknown ability animation slot {(int)animation}.");
        if (string.IsNullOrWhiteSpace(abilityName)) errors.Add("Ability name is required.");
        if (targeting.maximumTargets < 1) errors.Add("Maximum targets must be at least one.");
        if (targeting.minimumHealthPercent > targeting.maximumHealthPercent)
            errors.Add("Target health restriction minimum exceeds maximum.");
        if (!damage.enabled && !healing.enabled && !staminaEffect.enabled && !status.enabled && !timedModifiers.enabled && !casterRestoration.HasEffect)
            errors.Add("At least one effect must be enabled.");
        if (!damage.enabled && !healing.enabled &&
            (casterRestoration.healthFromDamage > 0f || casterRestoration.staminaFromDamage > 0f))
            errors.Add("Percentage-based caster restoration requires damage or healing.");
        if (damage.enabled && damage.amount <= 0f) errors.Add("Damage amount must be positive.");
        if (healing.enabled && healing.amount <= 0f) errors.Add("Healing amount must be positive.");
        if (status.enabled && status.type == StatusEffectType.None) errors.Add("Enabled status requires a type.");
        if (status.enabled && status.buildup <= 0f) errors.Add("Enabled status requires positive buildup.");
        if (status.enabled && (status.duration <= 0f || status.tickInterval <= 0f))
            errors.Add("Status duration and tick interval must be positive.");
        if (timedModifiers.enabled && (!(timedModifiers.duration > 0f) || float.IsInfinity(timedModifiers.duration) ||
            timedModifiers.modifiers.Count == 0))
            errors.Add("Timed stat modifiers require a finite positive duration and at least one modifier.");
        if (timedModifiers.enabled && timedModifiers.modifiers.Any(modifier =>
            !System.Enum.IsDefined(typeof(OverlayHeroes.Combat.CombatStat), modifier.stat) ||
            !System.Enum.IsDefined(typeof(OverlayHeroes.Combat.ModifierOperation), modifier.operation) ||
            float.IsNaN(modifier.value) || float.IsInfinity(modifier.value)))
            errors.Add("Each timed modifier requires a valid stat, operation, and finite value.");
        return errors;
    }

}
}
