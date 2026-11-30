using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Sisus.Init;
using OverlayHeroes.Combat;
using OverlayHeroes.Platform;
using UnityEngine.Serialization;

namespace OverlayHeroes.Runtime
{

public class Actor : MonoBehaviour<GameManager, HeroManager, EnemyManager>
{
    public GameManager m_GameManager { get; private set; }
    public HeroManager m_HeroManager { get; private set; }
    public EnemyManager m_EnemyManager { get; private set; }


    public ActionStat<int> currentLevel { get; private set; } = new ActionStat<int>();
    public event Action ResourcesChanged;
    public bool IsAlive => CombatantState?.IsAlive == true;
    public bool IsAscending => ascendingRemaining > 0f;
    internal bool CanReceiveAbilityEffects => IsAlive && !IsAscending;
    [SerializeField] protected Animator animator;
    [SerializeField] protected ActorStats m_BaseActorStats;
    [SerializeField] private ActorStats m_CurrentActorStats;
    protected Attributes m_BaseAttributes;
    [SerializeField] protected Attributes m_CurrentAttributes;
    [SerializeField] protected bool PreventOneShot;
    protected bool m_Busy;
    public CombatantState CombatantState { get; private set; }

    CombatResolver m_CombatResolver;

    private List<Ability> m_Abilities;
    private readonly Dictionary<Ability, Coroutine> abilityCooldowns = new Dictionary<Ability, Coroutine>();
    [SerializeField, Min(.01f)] private float ascendingDuration = 3f;
    private float ascendingRemaining;
    private bool initializationStarted;
    private bool retired;
    internal bool IsInitialized { get; private set; }

    private bool m_Resting;
    private float m_RestStaminaBonus = 5f;

    SpriteRenderer m_actorSprite;
    List<SpriteRenderer> m_SpriteRenderers;

    [FormerlySerializedAs("xpValue")]
    [SerializeField] public int essenceValue = 100;
    internal System.Numerics.BigInteger EssenceReward { get; set; }
    protected float essenceMultiplier = 1.75f;

    [SerializeField] ActorSprites m_actorSprites;

    protected override void Init(GameManager gameManager, HeroManager heroManager, EnemyManager enemyManager)
    {
        this.m_GameManager = gameManager;
        this.m_HeroManager = heroManager;
        this.m_EnemyManager = enemyManager;
    }

    protected virtual void Update()
    {
        if (!IsInitialized || !IsAlive)
            return;

        if (IsAscending)
        {
            if (m_HeroManager != null && m_HeroManager.DialogueCoordinator != null &&
                m_HeroManager.DialogueCoordinator.Queue.IsActive)
                return;

            float elapsed = Mathf.Min(ascendingRemaining, Time.deltaTime);
            m_CombatResolver.Regenerate(CombatantState, elapsed);
            ascendingRemaining -= elapsed;
            if (!IsAscending)
                SetActorSprite(ActorSpriteState.Idle);
            ResourcesChanged?.Invoke();
            return;
        }

        if (m_Busy)
            return;

        // cast abilities
        if (!m_Resting)
            CastAbility();
        m_CombatResolver.Regenerate(CombatantState, Time.deltaTime, m_Resting ? m_RestStaminaBonus : 1f);
        ResourcesChanged?.Invoke();
        if (m_Resting && CombatantState.Stamina >= CombatantState.MaximumStamina)
        {
            m_Resting = false;
            animator.SetBool("Recovery", false);
        }
    }

    internal void InitializeActor() => InitializeActorAtLevel(1);

    internal void InitializeActorAtLevel(int initialLevel)
    {
        if (IsInitialized)
            return;
        if (initializationStarted)
            throw new InvalidOperationException("Actor initialization already started.");
        if (initialLevel < 1)
            throw new ArgumentOutOfRangeException(nameof(initialLevel));
        initializationStarted = true;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        if (animator == null || !animator.isActiveAndEnabled ||
            (m_actorSprite = animator.GetComponentInChildren<SpriteRenderer>()) == null)
            throw new InvalidOperationException("Actor requires an active Animator and a SpriteRenderer.");

        m_SpriteRenderers = new List<SpriteRenderer>();
        SpriteRenderer[] sprites = this.GetComponentsInChildren<SpriteRenderer>();
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i].gameObject != gameObject)
            {
                m_SpriteRenderers.Add(sprites[i]);
            }
        }

        if (m_actorSprites.idle == null)
            m_actorSprites.idle = m_actorSprite.sprite;
        m_actorSprite.sprite = m_actorSprites.idle;

        InitializeActorData(initialLevel);
        if (!IsAlive)
            throw new InvalidOperationException("Actor must start with positive health.");
        StartCoroutine(BusyCooldown(1f * (int)UnityEngine.Random.Range(1f, 5f)));
        IsInitialized = true;
    }

    protected virtual void InitializeActorData(int initialLevel) { }

    protected void InitializeAbilities(IReadOnlyList<Ability> authoredAbilities)
    {
        if (authoredAbilities == null || authoredAbilities.Any(ability => ability == null))
            throw new InvalidOperationException("Actor ability list is missing or contains an empty entry.");

        m_Abilities = new List<Ability>(authoredAbilities.Count);
        foreach (Ability authoredAbility in authoredAbilities)
        {
            Ability ability = Instantiate(authoredAbility);
            m_Abilities.Add(ability);
            ability.Initialize(this, m_HeroManager, m_EnemyManager);
        }
    }

    private void OnDestroy()
    {
        RetireCombat();
    }

    private void ReleaseAbilities()
    {
        if (m_Abilities == null)
            return;
        foreach (Ability ability in m_Abilities)
            Destroy(ability);
        m_Abilities = null;
    }

    internal void RetireCombat()
    {
        if (retired)
            return;

        retired = true;
        CombatantState?.Retire();
        StopAllCoroutines();
        abilityCooldowns.Clear();
        ascendingRemaining = 0f;
        m_Busy = false;
        m_Resting = false;
        if (TryGetComponent(out StatusEffectHandler statuses))
            statuses.ClearStatuses();
        ReleaseAbilities();
    }

    public virtual void CastAbility()
    {
        if (!IsInitialized || !IsAlive || IsAscending || m_Busy || m_Abilities.Count == 0)
            return;

        foreach (var ability in m_Abilities)
        {
            if (ability != null && ability.CanUse())
            {
                float attackSpeed = Mathf.Max(.01f, GetCombatantState().GetStat(CombatStat.AttackSpeed));
                StartCoroutine(BusyCooldown(1f * (1f / attackSpeed) + 1f));
                abilityCooldowns[ability] =
                    StartCoroutine(AbilityCooldown(ability, ability.CooldownSeconds * (1f / attackSpeed) + 1f));
                ability.Use();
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
        abilityCooldowns.Remove(a);
    }

    protected void BeginAscending()
    {
        ascendingRemaining = Mathf.Max(.01f, ascendingDuration);
        foreach (Coroutine cooldown in abilityCooldowns.Values)
            StopCoroutine(cooldown);
        abilityCooldowns.Clear();
        foreach (Ability ability in m_Abilities)
            ability.isUseable = true;

        m_Resting = false;
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetBool("Recovery", false);
            animator.Play("Idle");
        }
        SetActorSprite(ActorSpriteState.LevelUp);
    }

    public void TakeDamage(DamageInfo damage)
    {
        if (CanReceiveAbilityEffects && damage != null && damage.Target == this)
        {
            Actor attacker = damage.Attacker;
            DamageResult result = m_CombatResolver.Damage(new DamageRequest(
                attacker != null ? attacker.GetCombatantState() : null, CombatantState, damage.DamageAmount,
                damage.CritChance, damage.CritMultiplier, damage.DamageType, damage.CanBeDodged));

            DamageObject damageObject = new DamageObject(damage.Attacker, damage.Target, result.Amount,
                result.Critical, result.Missed, damage.DamageType);
            if (result.Killed)
            {
                RetireCombat();
                SetActorSprite(ActorSpriteState.Death);
                if (animator != null && animator.runtimeAnimatorController != null)
                    animator.SetBool("Death", true);
                gameObject.AddComponent<PresentationExpiry>().Schedule(5f);
                Die(damage);
            }
            else if (!result.Missed && animator != null && animator.runtimeAnimatorController != null)
                animator.Play("Damaged");
            ResourcesChanged?.Invoke();

            CombatEvents.DamageResolved.Publish(damageObject);
        }
    }

    public void Heal(HealInfo healInfo)
    {
        if (CanReceiveAbilityEffects && healInfo != null && healInfo.Target == this)
        {
            m_CombatResolver.Heal(new HealingRequest(healInfo.Healer?.GetCombatantState(), CombatantState,
                healInfo.HealAmount, healInfo.CritChance, healInfo.CritMultiplier, healInfo.CanBeDodged));
            ResourcesChanged?.Invoke();
        }
    }

    public void ProcessStamina(float delta)
    {
        if (!CanReceiveAbilityEffects)
            return;

        if (m_CombatResolver.SpendStamina(CombatantState, delta))
        {
            m_Resting = true;
            if (animator != null && animator.runtimeAnimatorController != null)
                animator.SetBool("Recovery", true);
        }
        ResourcesChanged?.Invoke();
    }

    protected virtual void Die(DamageInfo damage) { }

    public void TriggerAbilityAnimation(string triggerName, Ability ability)
    {
        if (IsAlive && !IsAscending && ability != null)
            StartCoroutine(WaitForAnimationFrame("Attack", ability));
    }

    private IEnumerator WaitForAnimationFrame(string animationName, Ability ability)
    {
        float abilityActivationTime = 0f;
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.Play(animationName);
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            abilityActivationTime = stateInfo.length * 0.15f;
        }
        yield return new WaitForSeconds(abilityActivationTime);

        if (IsAlive && ability != null)
            ability.ResolveEffect();
    }

    public float HealthPercentage() =>
        CombatantState != null && CombatantState.MaximumHealth > 0f
            ? CombatantState.Health / CombatantState.MaximumHealth
            : 0f;

    public CombatantState GetCombatantState() => CombatantState;

    public IDisposable ApplyModifier(CombatModifier modifier) =>
        IsAlive ? CombatantState.Modifiers.Apply(modifier) : null;

    protected void ApplyBaseStats(ActorStats stats)
    {
        if (CombatantState == null)
        {
            CombatantState = CombatantStateFactory.Create(GetInstanceID().ToString(),
                this is Hero ? CombatFaction.Heroes : CombatFaction.Enemies, stats,
                stats.s_MaximumHealth, stats.s_MaximumStamina, PreventOneShot);
            m_CombatResolver = new CombatResolver(new UnityRandomSource(), new UnityCombatClock());
        }
        else
        {
            CombatantState.UpdateBaseStats(CombatantStateFactory.ToCombatStats(stats), refillResources: true);
        }
        m_CurrentActorStats = stats.Copy();
        ResourcesChanged?.Invoke();
    }

    protected void ApplyLevelUpStats(ActorStats stats)
    {
        float health = LevelUpRestoration.Calculate(CombatantState.Health, stats.s_MaximumHealth);
        float stamina = LevelUpRestoration.Calculate(CombatantState.Stamina, stats.s_MaximumStamina);
        CombatantState.UpdateBaseStatsAndResources(CombatantStateFactory.ToCombatStats(stats), health, stamina);
        m_CurrentActorStats = stats.Copy();
    }

    protected void NotifyLevelUpResources()
    {
        try
        {
            ResourcesChanged?.Invoke();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
        }
    }

    private sealed class UnityRandomSource : IRandomSource
    {
        public float NextUnit() => UnityEngine.Random.value;
    }

    private sealed class UnityCombatClock : ICombatClock
    {
        public double Now => Time.timeAsDouble;
    }

    public float StaminaPercentage() =>
        CombatantState != null && CombatantState.MaximumStamina > 0f
            ? CombatantState.Stamina / CombatantState.MaximumStamina
            : 0f;

    public ActorStats GetCurrentStats()
    {
        return GetStatsSnapshot(null, m_CurrentActorStats);
    }

    internal ActorStats GetStatsSnapshot(CombatStats preview, ActorStats source)
    {
        ActorStats snapshot = source?.Copy() ?? new ActorStats();
        CombatantState state = CombatantState;
        if (state == null && preview != null)
            state = new CombatantState("preview", CombatFaction.Heroes, preview);
        if (state == null)
            return snapshot;

        float Get(CombatStat stat) => state.GetStat(stat, preview);
        snapshot.s_MaximumHealth = preview?.MaximumHealth ?? state.MaximumHealth;
        snapshot.s_ArcaneEfficiency = Get(CombatStat.ArcanePower);
        snapshot.s_HolyPower = Get(CombatStat.HolyPower);
        snapshot.s_ItemDropChance = Get(CombatStat.Discovery);
        snapshot.s_MaximumStamina = preview?.MaximumStamina ?? state.MaximumStamina;
        snapshot.s_CriticalChance = Get(CombatStat.CriticalChance);
        snapshot.s_CriticalDamageMultiplier = Get(CombatStat.CriticalDamage);
        snapshot.s_HealthRegeneration = Get(CombatStat.HealthRegeneration);
        snapshot.s_StaminaRegeneration = Get(CombatStat.StaminaRegeneration);
        snapshot.s_AttackDamage = Get(CombatStat.AttackDamage);
        snapshot.s_AttackSpeed = Get(CombatStat.AttackSpeed);
        snapshot.s_AlchemyEfficiency = Get(CombatStat.AlchemyEfficiency);
        snapshot.s_DodgeChance = Get(CombatStat.DodgeChance);
        snapshot.s_MiracleEfficiency = Get(CombatStat.HealingEfficiency);
        snapshot.s_PhysicalResistance = Get(CombatStat.PhysicalResistance);
        snapshot.s_ArcaneResistance = Get(CombatStat.ArcaneResistance);
        snapshot.s_MiracleResistance = Get(CombatStat.HolyResistance);
        snapshot.s_ResistancePoison = Get(CombatStat.PoisonResistance);
        snapshot.s_ResistanceFreeze = Get(CombatStat.FreezeResistance);
        snapshot.s_ResistanceCurse = Get(CombatStat.CurseResistance);
        snapshot.s_ResistanceBleed = Get(CombatStat.BleedResistance);
        return snapshot;
    }

    public Attributes GetAttributes()
    {
        return m_CurrentAttributes?.Copy();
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
            m_actorSprite = animator != null ? animator.GetComponentInChildren<SpriteRenderer>() : null;
            if (m_actorSprite == null)
                return;
        }

        if (!IsAlive)
        {
            if (m_actorSprites.death != null)
                m_actorSprite.sprite = m_actorSprites.death;
            return;
        }

        if (IsAscending && state != ActorSpriteState.Death)
            state = ActorSpriteState.LevelUp;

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
                m_actorSprite.sprite = m_actorSprites.levelup != null ? m_actorSprites.levelup : m_actorSprites.idle;
                break;
            default:
                m_actorSprite.sprite = m_actorSprites.idle;
                Logging.Instance.Log($"Unknown actor sprite state: {state}. Defaulting to idle sprite.", LoggingLevel.Warning);
                break;
        }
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
