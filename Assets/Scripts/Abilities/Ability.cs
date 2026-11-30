using UnityEngine;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

public enum AbilityPower { Attack, Arcane, Holy, Alchemy }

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
    public AbilityCasterRestorationDefinition casterRestoration = new AbilityCasterRestorationDefinition();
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

    protected Actor owner;
    protected HeroManager heroManager;
    protected EnemyManager enemyManager;
    public float staminaCost;

    public AbilityPower power = AbilityPower.Attack;
    public DamageType damageType;

    internal float ScaleAmount(float amount) =>
        amount * PowerMultiplier() * (1f + AttributeValue() * scalingFactor);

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
    public float BaseDamage = 10f;
    protected float scaledDamage;

    public StatusEffectType statusEffectType; // Type of status effect to apply
    public float statusEffectDamage; // Damage per tick of the status effect
    public float statusEffectBuildup; // Amount of status effect buildup to apply
    public float statusEffectDuration = 10;
    public float statusEffectTick = .5f;
    protected float scaledBuildup;
    protected float scaledStatusDamage;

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
        isUseable = true;
    }

    internal List<Actor> LockTargets(out Dictionary<Actor, Actor> piercingSources)
    {
        piercingSources = null;
        if (!isUseable || !(useAuthoredPipeline ? AuthoredAbilityExecutor.MeetsOwnerConditions(this) : CheckCondition()))
            return null;

        if (useAuthoredPipeline && targeting.piercing)
            piercingSources = new Dictionary<Actor, Actor>();
        List<Actor> targets = useAuthoredPipeline
            ? AuthoredAbilityExecutor.SelectTargets(this, piercingSources)
            : SelectCastTargets();
        targets.RemoveAll(target => !IsValidTarget(target));
        int minimum = useAuthoredPipeline ? Mathf.Max(1, conditions.minimumValidTargets) : 1;
        return targets.Count >= minimum ? targets : null;
    }

    protected virtual List<Actor> SelectCastTargets() => new List<Actor> { owner };

    internal static bool IsValidTarget(Actor target)
    {
        if (target == null || !target.isActiveAndEnabled ||
            !target.IsAlive || !target.CombatantState.IsTargetable)
            return false;

        return target switch
        {
            Hero hero => hero.m_HeroManager != null && hero.m_HeroManager.GetHeroParty()?.Contains(hero) == true,
            Enemy enemy => enemy.m_EnemyManager != null && enemy.m_EnemyManager.GetEnemyList()?.Contains(enemy) == true,
            _ => true
        };
    }

    internal void ResolveEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets,
        Dictionary<Actor, Actor> piercingSources)
    {
        if (useAuthoredPipeline)
        {
            AuthoredAbilityExecutor.Execute(this, targets, piercingSources);
            return;
        }

        currentStats = owner.GetCurrentStats();
        scalingValue = AttributeValue();
        ProcessScalings();
        ApplyEffect(targets, lockedTargets);
    }

    public virtual bool CheckCondition() => useAuthoredPipeline && AuthoredAbilityExecutor.MeetsOwnerConditions(this);
    protected virtual void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets) { }

    public IReadOnlyList<string> ValidateAuthoredDefinition()
    {
        var errors = new List<string>();
        if (!useAuthoredPipeline) return errors;
        if (string.IsNullOrWhiteSpace(abilityName)) errors.Add("Ability name is required.");
        if (targeting.maximumTargets < 1) errors.Add("Maximum targets must be at least one.");
        if (targeting.minimumHealthPercent > targeting.maximumHealthPercent)
            errors.Add("Target health restriction minimum exceeds maximum.");
        if (!damage.enabled && !healing.enabled && !staminaEffect.enabled && !status.enabled && !casterRestoration.HasEffect)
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
        scaledDamage = BaseDamage * PowerMultiplier() * (1f + scalingValue * scalingFactor);
        scaledBuildup = statusEffectBuildup * PowerMultiplier() * (1f + scalingValue * scalingFactor);
        scaledStatusDamage = statusEffectDamage * PowerMultiplier() * (1f + scalingValue * scalingFactor);
    }
}
}
