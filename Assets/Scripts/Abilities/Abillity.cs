using UnityEngine;
using System;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "New Ability", menuName = "Ability/Composed Ability")]
public class Ability : ScriptableObject
{
    [Header("Authored Pipeline")]
    [SerializeField] bool useAuthoredPipeline;
    public AbilityTargetingDefinition targeting = new AbilityTargetingDefinition();
    public AbilityConditionDefinition conditions = new AbilityConditionDefinition();
    public AbilityCostDefinition cost = new AbilityCostDefinition();
    public AbilityCooldownDefinition cooldownDefinition = new AbilityCooldownDefinition();
    public AbilityDamageDefinition damage = new AbilityDamageDefinition();
    public AbilityHealingDefinition healing = new AbilityHealingDefinition();
    public AbilityStaminaEffectDefinition staminaEffect = new AbilityStaminaEffectDefinition();
    public AbilityStatusDefinition status = new AbilityStatusDefinition();
    public AbilityVfxDefinition vfx = new AbilityVfxDefinition();

    public bool UsesAuthoredPipeline => useAuthoredPipeline;
    public Actor Owner => owner;
    public float StaminaCost => useAuthoredPipeline ? cost.stamina : staminaCost;
    public float CooldownSeconds => useAuthoredPipeline ? cooldownDefinition.seconds : cooldown;

    private void OnEnable()
    {
        if (GetType() == typeof(Ability))
            useAuthoredPipeline = true;
    }

    public string abilityName;
    public float cooldown;
    public string animationName = "Attack"; // Animation state to play

    protected float lastUsedTime;
    protected Actor owner;
    protected HeroManager heroManager;
    protected EnemyManager enemyManager;
    public float staminaCost;

    public DamageType damageType;
    public float BaseDamage = 10f;
    protected float scaledDamage;

    public StatusEffectType statusEffectType; // Type of status effect to apply
    public float statusEffectDamage; // Damage per tick of the status effect
    public float statusEffectBuildup; // Amount of status effect buildup to apply
    public float statusEffectDuration = 10;
    public float statusEffectTick = .5f;
    protected float scaledBuildup;
    protected float scaledStatusDamage;
    protected float scalingFactorStatus = 0f;

    public AttributeList scalingAttribute;
    protected int scalingValue = 1; // Value of the attribute used for scaling
    public float scalingFactor = .1f;

    protected ActorStats currentStats;

    public GameObject effectPrefab; // Prefab to instantiate for visual effects

    public bool isUseable;

    public Sprite icon; // Icon for UI representation

    public void Initialize(Actor owner, HeroManager heroManager, EnemyManager enemyManager)
    {
        this.owner = owner;
        this.heroManager = heroManager;
        this.enemyManager = enemyManager;
        lastUsedTime = 0;
        isUseable = true;
    }

    public bool CanUse()
    {
        return isUseable && (useAuthoredPipeline ? AuthoredAbilityExecutor.CanUse(this) : CheckCondition());
    }

    public void Use()
    {
        if (useAuthoredPipeline ? AuthoredAbilityExecutor.CanUse(this) : CheckCondition())
        {
            lastUsedTime = Time.time;
            owner.TriggerAbilityAnimation(animationName, this);
            //ApplyEffect();
        }
        else
            return;
    }

    internal void ResolveEffect()
    {
        if (!useAuthoredPipeline && owner != null)
        {
            currentStats = owner.GetCurrentStats();
            SetScalingValue();
            ProcessScalings();
        }

        ApplyEffect();
    }

    private void SetScalingValue()
    {
        Attributes attributes = owner.GetAttributes();
        switch (scalingAttribute)
        {
            case AttributeList.Vitality:
                scalingValue = attributes.Vitality;
                break;
            case AttributeList.Strength:
                scalingValue = attributes.Strength;
                break;
            case AttributeList.Dexterity:
                scalingValue = attributes.Dexterity;
                break;
            case AttributeList.Intelligence:
                scalingValue = attributes.Intelligence;
                break;
            case AttributeList.Faith:
                scalingValue = attributes.Faith;
                break;
            case AttributeList.Endurance:
                scalingValue = attributes.Endurance;
                break;
            case AttributeList.Willpower:
                scalingValue = attributes.Willpower;
                break;
            case AttributeList.Constitution:
                scalingValue = attributes.Constitution;
                break;
            case AttributeList.Luck:
                scalingValue = attributes.Luck;
                break;
            default:
                scalingValue = 1;
                break;
        }
    }

    // Each ability will implement its own condition check and effect application
    public virtual bool CheckCondition() => useAuthoredPipeline && AuthoredAbilityExecutor.CanUse(this);
    public virtual void ApplyEffect()
    {
        if (useAuthoredPipeline)
            AuthoredAbilityExecutor.Execute(this);
    }

    public IReadOnlyList<string> ValidateAuthoredDefinition()
    {
        var errors = new List<string>();
        if (!useAuthoredPipeline) return errors;
        if (string.IsNullOrWhiteSpace(abilityName)) errors.Add("Ability name is required.");
        if (targeting.maximumTargets < 1) errors.Add("Maximum targets must be at least one.");
        if (targeting.minimumHealthPercent > targeting.maximumHealthPercent)
            errors.Add("Target health restriction minimum exceeds maximum.");
        if (!damage.enabled && !healing.enabled && !staminaEffect.enabled && !status.enabled)
            errors.Add("At least one effect must be enabled.");
        if (damage.enabled && damage.amount <= 0f) errors.Add("Damage amount must be positive.");
        if (healing.enabled && healing.amount <= 0f) errors.Add("Healing amount must be positive.");
        if (status.enabled && status.type == StatusEffectType.None) errors.Add("Enabled status requires a type.");
        if (status.enabled && status.buildup <= 0f) errors.Add("Enabled status requires positive buildup.");
        if (status.enabled && (status.duration <= 0f || status.tickInterval <= 0f))
            errors.Add("Status duration and tick interval must be positive.");
        return errors;
    }

    public virtual void ApplyParticleEffect(List<Actor> targets = null, float yOffset = 1f)
    {
        if (targets == null || targets.Count == 0)
        {
            Logging.Instance.Log($"No targets specified for ability {abilityName} cast by {owner.name}", LoggingLevel.Verbose);
            return;
        }
        Logging.Instance.Log($"Applying particle effect of ability {abilityName} cast by {owner.name}", LoggingLevel.Verbose);
        if (effectPrefab == null)
            return;

        foreach (Actor T in targets)
        {
            if (T == null)
                continue;
            GameObject effect = Instantiate(effectPrefab, T.transform.position + Vector3.up * yOffset, Quaternion.identity);
            Destroy(effect, 2f); // Destroy the effect after 2 seconds
        }
    }

    private void ProcessScalings()
    {
        scaledDamage = BaseDamage * currentStats.s_AttackDamage * (1f + scalingValue * scalingFactor);
        scaledBuildup = statusEffectBuildup * currentStats.s_AlchemyEfficiency;
        scaledStatusDamage = statusEffectDamage * currentStats.s_AttackDamage * (1f + scalingValue * scalingFactorStatus);
    }
}
}
