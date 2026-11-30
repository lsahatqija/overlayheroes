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
    public CombatActivity Activity { get; private set; }
    public ActorHealthState HealthState => AuthoredAbilityExecutor.ClassifyHealth(HealthPercentage());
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
    private readonly Dictionary<Ability, double> abilityCooldowns = new Dictionary<Ability, double>();
    private double castTime;
    private double recoveryUntil;
    private PendingCast pendingCast;
    private const float BaseWindupSeconds = .15f;
    private const float CancelledCooldownSeconds = 1f;
    [SerializeField, Min(.01f)] private float ascendingDuration = 3f;
    private float ascendingRemaining;
    private bool initializationStarted;
    private bool retired;
    internal bool IsInitialized { get; private set; }

    SpriteRenderer m_actorSprite;
    List<SpriteRenderer> m_SpriteRenderers;

    [FormerlySerializedAs("xpValue")]
    [SerializeField] public int essenceValue = 100;
    internal System.Numerics.BigInteger EssenceReward { get; set; }
    protected float essenceMultiplier = 1.75f;

    [SerializeField] ActorSprites m_actorSprites;

    private bool IsDialogueActive => m_HeroManager != null && m_HeroManager.IsDialogueActive;

    private sealed class PendingCast
    {
        internal readonly Ability Ability;
        internal readonly List<Actor> Targets;
        internal readonly Dictionary<Actor, Actor> PiercingSources;
        internal readonly double ResolveAt;
        internal readonly float PaidStamina;

        internal PendingCast(Ability ability, List<Actor> targets, Dictionary<Actor, Actor> piercingSources,
            double resolveAt, float paidStamina)
        {
            Ability = ability;
            Targets = targets;
            PiercingSources = piercingSources;
            ResolveAt = resolveAt;
            PaidStamina = paidStamina;
        }
    }

    protected override void Init(GameManager gameManager, HeroManager heroManager, EnemyManager enemyManager)
    {
        this.m_GameManager = gameManager;
        this.m_HeroManager = heroManager;
        this.m_EnemyManager = enemyManager;
    }

    protected virtual void Update() => AdvanceCombat(Time.deltaTime);

    private void AdvanceCombat(float seconds)
    {
        if (!IsInitialized || !IsAlive || IsDialogueActive)
            return;

        bool wasRecovering = castTime < recoveryUntil;
        castTime += seconds;
        if (wasRecovering && castTime >= recoveryUntil)
            SetActorSprite(ActorSpriteState.Idle);
        foreach (Ability ability in m_Abilities)
            if (abilityCooldowns.TryGetValue(ability, out double readyAt) && castTime >= readyAt)
            {
                abilityCooldowns.Remove(ability);
                ability.isUseable = true;
            }

        if (pendingCast != null && castTime >= pendingCast.ResolveAt)
        {
            ResolvePendingCast();
            if (!IsAlive)
                return;
        }

        RegenerateResources(seconds);
        CastAbility();
    }

    private void RegenerateResources(float seconds)
    {
        float healthBefore = CombatantState.Health;
        float staminaBefore = CombatantState.Stamina;
        if (IsAscending)
        {
            float elapsed = Mathf.Min(ascendingRemaining, seconds);
            m_CombatResolver.Regenerate(CombatantState, elapsed);
            ascendingRemaining -= elapsed;
            seconds -= elapsed;
            if (!IsAscending)
                SetActorSprite(ActorSpriteState.Idle);
        }

        if (Activity == CombatActivity.Recovering)
        {
            float missing = CombatantState.MaximumStamina - CombatantState.Stamina;
            float rate = CombatantState.GetStat(CombatStat.StaminaRegeneration) * .5f;
            float recoverySeconds = missing <= 0f ? 0f : rate > 0f ? Mathf.Min(missing / rate, seconds) : seconds;
            m_CombatResolver.Regenerate(CombatantState, recoverySeconds, CombatActivity.Recovering);
            seconds -= recoverySeconds;
            if (CombatantState.Stamina >= CombatantState.MaximumStamina)
                SetActivity(CombatActivity.Normal);
        }
        m_CombatResolver.Regenerate(CombatantState, seconds, Activity);

        if (CombatantState.Health != healthBefore || CombatantState.Stamina != staminaBefore)
            ResourcesChanged?.Invoke();
    }

    internal void SetEncounterResting(bool resting)
    {
        if (!IsAlive || (!resting && Activity != CombatActivity.Resting))
            return;

        SetActivity(resting ? CombatActivity.Resting : CombatActivity.Normal);
        if (resting && pendingCast != null)
        {
            PendingCast cast = pendingCast;
            pendingCast = null;
            CancelCast(cast);
        }
    }

    private void SetActivity(CombatActivity activity)
    {
        if (Activity == activity)
            return;

        bool wasRecovering = Activity == CombatActivity.Recovering;
        Activity = activity;
        bool recovering = activity == CombatActivity.Recovering;
        if (wasRecovering != recovering && animator != null && animator.runtimeAnimatorController != null)
            animator.SetBool("Recovery", recovering);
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
            ability.Initialize(this);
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
        pendingCast = null;
        recoveryUntil = 0;
        ascendingRemaining = 0f;
        m_Busy = false;
        Activity = CombatActivity.Normal;
        if (TryGetComponent(out StatusEffectHandler statuses))
            statuses.ClearStatuses();
        ReleaseAbilities();
    }

    public virtual void CastAbility()
    {
        if (!IsInitialized || !IsAlive || Activity != CombatActivity.Normal || IsAscending || IsDialogueActive ||
            m_Busy || pendingCast != null || castTime < recoveryUntil)
            return;

        foreach (var ability in m_Abilities)
        {
            List<Actor> targets = ability.LockTargets(out var piercingSources);
            if (targets == null)
                continue;

            float actionTime = 1f / Mathf.Max(.01f, CombatantState.GetStat(CombatStat.AttackSpeed));
            float staminaBefore = CombatantState.Stamina;
            SpendStamina(ability.StaminaCost);
            pendingCast = new PendingCast(ability, targets, piercingSources, castTime + BaseWindupSeconds * actionTime,
                staminaBefore - CombatantState.Stamina);
            recoveryUntil = castTime + actionTime + 1f;
            SetCooldown(ability, ability.CooldownSeconds * actionTime + 1f);
            if (animator != null && animator.runtimeAnimatorController != null)
                animator.Play("Attack");
            SetActorSprite(ActorSpriteState.Attack);
            ResourcesChanged?.Invoke();
            return;
        }
    }

    private void ResolvePendingCast()
    {
        PendingCast cast = pendingCast;
        pendingCast = null;
        List<Actor> surviving = cast.Targets.FindAll(Ability.IsValidTarget);
        if (surviving.Count == 0)
            CancelCast(cast);

        foreach (Actor target in cast.Targets)
            if (target != null && !surviving.Contains(target))
            {
                DamageType damageType = cast.Ability.damage.type;
                CombatEvents.DamageResolved.PublishSafely(
                    new DamageObject(this, target, 0f, false, DamageOutcome.Miss, damageType), Debug.LogException);
            }

        if (IsAlive && surviving.Count > 0)
            cast.Ability.ResolveEffect(surviving, cast.PiercingSources);
    }

    private void CancelCast(PendingCast cast)
    {
        recoveryUntil = castTime;
        SetCooldown(cast.Ability, CancelledCooldownSeconds);
        m_CombatResolver.RestoreStamina(CombatantState, cast.PaidStamina * .5f);
        SetActorSprite(ActorSpriteState.Idle);
        ResourcesChanged?.Invoke();
    }

    IEnumerator BusyCooldown(float cooldown = 1f)
    {
        m_Busy = true;
        yield return new WaitForSeconds(cooldown * .5f);
        SetActorSprite(ActorSpriteState.Idle);
        yield return new WaitForSeconds(cooldown * .5f);
        m_Busy = false;
    }

    private void SetCooldown(Ability ability, float seconds)
    {
        ability.isUseable = false;
        abilityCooldowns[ability] = castTime + seconds;
    }

    protected void BeginAscending()
    {
        ascendingRemaining = Mathf.Max(.01f, ascendingDuration);
        abilityCooldowns.Clear();
        foreach (Ability ability in m_Abilities)
            ability.isUseable = true;

        SetActivity(CombatActivity.Normal);
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.Play("Idle");
        }
        SetActorSprite(ActorSpriteState.LevelUp);
    }

    public float TakeDamage(DamageInfo damage)
    {
        if (CanReceiveAbilityEffects && damage != null && damage.Target == this)
        {
            Actor attacker = damage.Attacker;
            DamageResult result = m_CombatResolver.Damage(new DamageRequest(
                attacker != null ? attacker.GetCombatantState() : null, CombatantState, damage.DamageAmount,
                damage.CritChance, damage.CritMultiplier, damage.DamageType, damage.CanBeDodged));

            DamageObject damageObject = new DamageObject(damage.Attacker, damage.Target, result.Amount,
                result.Critical, result.Outcome, damage.DamageType);
            if (result.Killed)
            {
                RetireCombat();
                SetActorSprite(ActorSpriteState.Death);
                if (animator != null && animator.runtimeAnimatorController != null)
                    animator.SetBool("Death", true);
                gameObject.AddComponent<PresentationExpiry>().Schedule(5f);
                Die(damage);
            }
            else if (result.Outcome == DamageOutcome.Hit && animator != null && animator.runtimeAnimatorController != null)
                animator.Play("Damaged");
            ResourcesChanged?.Invoke();

            CombatEvents.DamageResolved.Publish(damageObject);
            return result.Amount;
        }
        return 0f;
    }

    internal void RestoreCastResources(float health, float stamina)
    {
        if (!CanReceiveAbilityEffects)
            return;

        float staminaBefore = CombatantState.Stamina;
        float appliedHealing = m_CombatResolver.RestoreHealth(CombatantState, health);
        m_CombatResolver.RestoreStamina(CombatantState, stamina);
        if (appliedHealing > 0f || CombatantState.Stamina != staminaBefore)
            ResourcesChanged?.Invoke();
        if (appliedHealing > 0f)
            CombatEvents.HealingResolved.Publish(new HealInfo(this, this, appliedHealing, 0f, 1f, false));
    }

    public float Heal(HealInfo healInfo)
    {
        if (CanReceiveAbilityEffects && healInfo != null && healInfo.Target == this)
        {
            float applied = m_CombatResolver.Heal(new HealingRequest(healInfo.Healer?.GetCombatantState(), CombatantState,
                healInfo.HealAmount, healInfo.CritChance, healInfo.CritMultiplier, healInfo.CanBeDodged));
            ResourcesChanged?.Invoke();
            return applied;
        }
        return 0f;
    }

    public void ProcessStamina(float delta)
    {
        if (!CanReceiveAbilityEffects)
            return;

        SpendStamina(delta);
        ResourcesChanged?.Invoke();
    }

    private void SpendStamina(float delta)
    {
        if (m_CombatResolver.SpendStamina(CombatantState, delta) && Activity == CombatActivity.Normal)
            SetActivity(CombatActivity.Recovering);
    }

    protected virtual void Die(DamageInfo damage) { }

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
