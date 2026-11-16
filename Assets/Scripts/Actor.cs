using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Sisus.Init;
using OverlayHeroes.Combat;
using UnityEngine.Serialization;

namespace OverlayHeroes.Runtime
{

public class Actor : MonoBehaviour<GameManager, HeroManager, EnemyManager, LevelManager>
{
    public GameManager m_GameManager { get; private set; }
    public HeroManager m_HeroManager { get; private set; }
    public EnemyManager m_EnemyManager { get; private set; }
    public LevelManager m_LevelManager { get; private set; }


    public ActionStat<int> currentLevel { get; private set; } = new ActionStat<int>();
    public ActionStat<float> m_CurrentHealth { get; protected set; } = new ActionStat<float>();
    public ActionStat<float> m_CurrentStamina { get; protected set; } = new ActionStat<float>();
    [SerializeField] protected Animator animator;
    [SerializeField] protected ActorStats m_BaseActorStats;
    public ActorStats m_CurrentActorStats;
    protected Attributes m_BaseAttributes;
    public Attributes m_CurrentAttributes;
    public bool PreventOneShot = false;
    protected bool m_Busy;
    [HideInInspector] public bool m_Targetable;
    [HideInInspector] public bool m_IsAlive;
    public CombatantState CombatantState { get; private set; }

    CombatResolver m_CombatResolver;

    protected List<Ability> m_Abilities;

    private bool m_Resting;
    private float m_RestStaminaBonus = 5f;

    SpriteRenderer m_actorSprite;
    List<SpriteRenderer> m_SpriteRenderers;

    [FormerlySerializedAs("xpValue")]
    [SerializeField] public int essenceValue = 100;
    protected float essenceMultiplier = 1.75f;

    [SerializeField] ActorSprites m_actorSprites;
    Coroutine actorSpriteResetCoroutine;

    protected override void Init(GameManager gameManager, HeroManager heroManager, EnemyManager enemyManager, LevelManager levelManager)
    {
        this.m_GameManager = gameManager;
        this.m_HeroManager = heroManager;
        this.m_EnemyManager = enemyManager;
        this.m_LevelManager = levelManager;
    }

    protected virtual void Update()
    {
        if (!m_IsAlive || m_Busy)
        {
            return;
        }

        // cast abilities
        if (!m_Resting)
            CastAbility();

        EnsureCombatRuntime();
        m_CombatResolver.Regenerate(CombatantState, Time.deltaTime, m_Resting ? m_RestStaminaBonus : 1f);
        SyncFromCombatant();
        if (m_Resting && CombatantState.Stamina >= CombatantState.Stats.MaximumStamina)
        {
            m_Resting = false;
            animator.SetBool("Recovery", false);
        }
    }

    public virtual void InitializeActor()
    {
        m_IsAlive = true;
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        //InitializeStats();

        m_SpriteRenderers = new List<SpriteRenderer>();
        SpriteRenderer[] sprites = this.GetComponentsInChildren<SpriteRenderer>();
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i].gameObject != gameObject)
            {
                m_SpriteRenderers.Add(sprites[i]);
            }
        }

        if (animator != null)
        {
            m_actorSprite = animator.GetComponentInChildren<SpriteRenderer>();
        }

        if (m_actorSprite != null)
        {
            if (m_actorSprites.idle == null)
            {
                m_actorSprites.idle = m_actorSprite.sprite;
                //Logging.Instance.Log("Idle sprite is not set for actor. Defaulting to original.", LoggingLevel.Info);
            }

            SetActorSprite(ActorSpriteState.Idle);
        }

        StartCoroutine(BusyCooldown(1f * (int)UnityEngine.Random.Range(1f, 5f)));
    }

    protected void InitializeAbilities()
    {
        List<Ability> abilities = new List<Ability>();
        foreach (var ability in m_Abilities)
        {
            abilities.Add(Instantiate(ability));
        }
        m_Abilities = abilities;
    }

    protected void InitializeStats()
    {
        m_CurrentActorStats.s_MaximumHealth = m_BaseActorStats.s_MaximumHealth;
        m_CurrentActorStats.s_MaximumStamina = m_BaseActorStats.s_MaximumStamina;
        m_CurrentActorStats.s_HealthRegeneration = m_BaseActorStats.s_HealthRegeneration;
        m_CurrentActorStats.s_StaminaRegeneration = m_BaseActorStats.s_StaminaRegeneration;
        m_CurrentActorStats.s_AttackDamage = m_BaseActorStats.s_AttackDamage;
        m_CurrentActorStats.s_AttackSpeed = m_BaseActorStats.s_AttackSpeed;
        m_CurrentActorStats.s_CriticalChance = m_BaseActorStats.s_CriticalChance;
        m_CurrentActorStats.s_CriticalDamageMultiplier = m_BaseActorStats.s_CriticalDamageMultiplier;
        m_CurrentActorStats.s_DodgeChance = m_BaseActorStats.s_DodgeChance;
        m_CurrentActorStats.s_ArcaneEfficiency = m_BaseActorStats.s_ArcaneEfficiency;
        m_CurrentActorStats.s_MiracleEfficiency = m_BaseActorStats.s_MiracleEfficiency;
        m_CurrentActorStats.s_PhysicalResistance = m_BaseActorStats.s_PhysicalResistance;
        m_CurrentActorStats.s_ArcaneResistance = m_BaseActorStats.s_ArcaneResistance;
        m_CurrentActorStats.s_MiracleResistance = m_BaseActorStats.s_MiracleResistance;
        m_CurrentActorStats.s_ResistanceCurse = m_BaseActorStats.s_ResistanceCurse;
        m_CurrentActorStats.s_ResistanceFreeze = m_BaseActorStats.s_ResistanceFreeze;
        m_CurrentActorStats.s_ResistancePoison = m_BaseActorStats.s_ResistancePoison;
        m_CurrentActorStats.s_ResistanceBleed = m_BaseActorStats.s_ResistanceBleed;
        m_CurrentActorStats.s_ItemDropChance = m_BaseActorStats.s_ItemDropChance;

        m_CurrentHealth.Value = m_CurrentActorStats.s_MaximumHealth;
        m_CurrentStamina.Value = m_CurrentActorStats.s_MaximumStamina;
        RebuildCombatantState();
    }

    public virtual void CastAbility()
    {
        if (m_Busy || m_Abilities.Count == 0)
            return;

        foreach (var ability in m_Abilities)
        {
            if (ability != null && ability.CanUse())
            {
                float attackSpeed = Mathf.Max(.01f, GetCombatantState().GetStat(CombatStat.AttackSpeed));
                StartCoroutine(BusyCooldown(1f * (1f / attackSpeed) + 1f));
                StartCoroutine(AbilityCooldown(ability, ability.CooldownSeconds * (1f / attackSpeed) + 1f));
                ability.Use(m_CurrentActorStats);
                Logging.Instance.Log($"{this.name} is casting ability {ability.abilityName}", LoggingLevel.Verbose);
                ProcessStamina(ability.StaminaCost);
                SetActorSprite(ActorSpriteState.Attack);
                break;
            }
        }
    }

    IEnumerator BusyCooldown(float cooldown = 1f)
    {
        m_Busy = true;
        yield return new WaitForSeconds(cooldown * .5f);
        SetActorSprite(ActorSpriteState.Idle);
        yield return new WaitForSeconds(cooldown * .5f);
        m_Busy = false;
    }

    IEnumerator AbilityCooldown(Ability a, float cooldown = 1f)
    {
        a.isUseable = false;
        yield return new WaitForSeconds(cooldown);
        a.isUseable = true;
    }

    public void TakeDamage(DamageInfo damage)
    {
        if (damage != null && damage.Target == this)
        {
            EnsureCombatRuntime();
            CombatantState.PreventOneShot = PreventOneShot;
            DamageResult result = m_CombatResolver.Damage(new DamageRequest(
                damage.Attacker?.GetCombatantState(), CombatantState, damage.DamageAmount,
                damage.CritChance, damage.CritMultiplier, damage.DamageType, damage.CanBeDodged));

            DamageObject damageObject = new DamageObject(damage.Attacker, damage.Target, result.Amount,
                result.Critical, result.Missed, damage.DamageType);
            if (result.Killed)
            {
                Die(damage);
                animator?.SetBool("Death", true);
            }
            else if (!result.Missed)
                animator?.Play("Damaged");
            SyncFromCombatant();

            CombatEvents.DamageResolved.Publish(damageObject);
        }
    }

    public void Heal(HealInfo healInfo)
    {
        if (healInfo != null && healInfo.Target == this)
        {
            EnsureCombatRuntime();
            m_CombatResolver.Heal(new HealingRequest(healInfo.Healer?.GetCombatantState(), CombatantState,
                healInfo.HealAmount, healInfo.CritChance, healInfo.CritMultiplier, healInfo.CanBeDodged));
            SyncFromCombatant();
        }
    }

    public void ProcessStamina(float delta)
    {
        EnsureCombatRuntime();
        if (m_CombatResolver.SpendStamina(CombatantState, delta))
        {
            m_Resting = true;
            animator?.SetBool("Recovery", true);
        }
        SyncFromCombatant();
    }

    public virtual void Die(object parameter)
    {
        if (!m_IsAlive)
            return;

        DamageInfo damage = parameter as DamageInfo;
        Logging.Instance.Log($"{damage.Target.name} was killed by {damage.Attacker.name}", LoggingLevel.Verbose);

        SyncFromCombatant();

        SetActorSprite(ActorSpriteState.Death);
    }

    public void TriggerAbilityAnimation(string triggerName, Ability ability)
    {
        //animator.Play("Attack");
        triggerName = "Attack";
        if (ability != null)
            StartCoroutine(WaitForAnimationFrame(triggerName, ability));
    }

    private IEnumerator WaitForAnimationFrame(string animationName, Ability ability)
    {
        animator.Play(animationName);

        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        float abilityActivationTime = stateInfo.length * 0.15f; // Activate at 15% of the animation
        yield return new WaitForSeconds(abilityActivationTime);

        ability.ApplyEffect();
    }

    public float HealthPercentage()
    {
        return m_CurrentHealth.Value / m_CurrentActorStats.s_MaximumHealth;
    }

    public CombatantState GetCombatantState()
    {
        EnsureCombatRuntime();
        return CombatantState;
    }

    public IDisposable ApplyModifier(CombatModifier modifier) => GetCombatantState().Modifiers.Apply(modifier);

    protected void RebuildCombatantState()
    {
        if (m_CurrentActorStats == null)
            return;

        CombatantState = CombatantStateFactory.Create(GetInstanceID().ToString(),
            this is Hero ? CombatFaction.Heroes : CombatFaction.Enemies, m_CurrentActorStats,
            m_CurrentHealth.Value, m_CurrentStamina.Value, PreventOneShot);
        EnsureResolver();
        SyncFromCombatant();
    }

    private void EnsureCombatRuntime()
    {
        if (CombatantState == null)
            RebuildCombatantState();
        else if (m_CurrentActorStats != null)
            CombatantStateFactory.UpdateStats(CombatantState, m_CurrentActorStats);
        EnsureResolver();
    }

    private void EnsureResolver()
    {
        if (m_CombatResolver == null)
            m_CombatResolver = new CombatResolver(new UnityRandomSource(), new UnityCombatClock());
    }

    private void SyncFromCombatant()
    {
        if (CombatantState == null)
            return;
        m_CurrentHealth.Value = CombatantState.Health;
        m_CurrentStamina.Value = CombatantState.Stamina;
        m_IsAlive = CombatantState.IsAlive;
        m_Targetable = CombatantState.IsTargetable;
    }

    private sealed class UnityRandomSource : IRandomSource
    {
        public float NextUnit() => UnityEngine.Random.value;
    }

    private sealed class UnityCombatClock : ICombatClock
    {
        public double Now => Time.timeAsDouble;
    }

    public float StaminaPercentage()
    {
        return m_CurrentStamina.Value / m_CurrentActorStats.s_MaximumStamina;
    }

    public ActorStats GetCurrentStats()
    {
        return m_CurrentActorStats;
    }

    public Attributes GetAttributes()
    {
        return m_CurrentAttributes;
    }

    public virtual void Deinitialize(object parameter)
    {
        
    }

    private void OnMouseEnter()
    {
        foreach (var spriteRenderer in m_SpriteRenderers)
        {
            spriteRenderer.color = new Color(1, 1, 1, .2f);
            Logging.Instance.Log("Making sprite transparent", LoggingLevel.Verbose);
        }
    }

    private void OnMouseExit()
    {
        foreach (var spriteRenderer in m_SpriteRenderers)
        {
            spriteRenderer.color = new Color(1, 1, 1, 1f);
        }
    }

    public void SetActorSprite(ActorSpriteState state)
    {
        if (m_actorSprite == null)
        {
            m_actorSprite = animator.GetComponentInChildren<SpriteRenderer>();
        }

        if (!m_IsAlive)
        {
            if (m_actorSprites.death != null)
                m_actorSprite.sprite = m_actorSprites.death;
            return;
        }

        Logging.Instance.Log($"Setting actor sprite to state: {state}", LoggingLevel.Verbose);
        switch (state)
        {
            case ActorSpriteState.Idle: // idle
                m_actorSprite.sprite = m_actorSprites.idle;
                break;
            case ActorSpriteState.Attack: // attack
                if (m_actorSprites.attack != null)
                    m_actorSprite.sprite = m_actorSprites.attack;
                break;
            case ActorSpriteState.Ability: // ability
                if (m_actorSprites.ability != null)
                m_actorSprite.sprite = m_actorSprites.ability;
                break;
            case ActorSpriteState.Ultimate: // ultimate
                if (m_actorSprites.ultimate != null)
                    m_actorSprite.sprite = m_actorSprites.ultimate;
                break;
            case ActorSpriteState.Death: // death
                if (m_actorSprites.death != null)
                    m_actorSprite.sprite = m_actorSprites.death;
                break;
            case ActorSpriteState.LevelUp: // level up
                if (m_actorSprites.levelup != null)
                    m_actorSprite.sprite = m_actorSprites.levelup;
                StartCoroutine(BusyCooldown(2.5f));
                break;
            default:
                m_actorSprite.sprite = m_actorSprites.idle;
                Logging.Instance.Log($"Unknown actor sprite state: {state}. Defaulting to idle sprite.", LoggingLevel.Warning);
                break;
        }

        if (actorSpriteResetCoroutine != null)
        {
            StopCoroutine(actorSpriteResetCoroutine);
            actorSpriteResetCoroutine = null;
        }
        
        if (state == ActorSpriteState.LevelUp)
            actorSpriteResetCoroutine = StartCoroutine(ResetActorSpriteToIdle(4f));
    }

    IEnumerator ResetActorSpriteToIdle(float time)
    {
        yield return new WaitForSeconds(time); // wait for 1 second before resetting to idle

        SetActorSprite(ActorSpriteState.Idle);
    }
}


[Serializable]
public struct ActorSprites
{
    public Sprite idle;
    public Sprite death;
    public Sprite attack;
    public Sprite ability;
    public Sprite ultimate;
    public Sprite levelup;
}

public enum ActorSpriteState
{
    Idle,
    Attack,
    Ability,
    Ultimate,
    Death,
    LevelUp
}
}
