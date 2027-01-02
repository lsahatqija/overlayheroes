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
    internal bool IsIntroducing => Time.timeAsDouble < introEndsAt;
    public bool IsTargetable => IsInitialized && !IsIntroducing && CombatantState?.IsTargetable == true;
    internal bool CanReceiveAbilityEffects => IsTargetable && !IsAscending;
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
    private double introEndsAt;
    private bool retired;
    internal bool IsInitialized { get; private set; }

    private ActorPresentation presentation;

    [FormerlySerializedAs("xpValue")]
    [SerializeField] public int essenceValue = 100;
    internal System.Numerics.BigInteger EssenceReward { get; set; }
    protected float essenceMultiplier = 1.75f;

    internal bool IsDialogueActive => m_HeroManager != null && m_HeroManager.IsDialogueActive;
    internal bool IsGameplayPaused => IsDialogueActive || m_GameManager?.CurrentGameState == GameState.Reward;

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
        if (!IsInitialized || !IsAlive || IsGameplayPaused)
            return;

        AdvanceActorEffects(seconds);
        if (!IsAlive)
            return;
        bool wasRecovering = castTime < recoveryUntil;
        castTime += seconds;
        if (wasRecovering && castTime >= recoveryUntil)
            RefreshPresentation();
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
            m_CombatResolver.Regenerate(CombatantState, elapsed, CombatActivity.Ascending);
            ascendingRemaining -= elapsed;
            seconds -= elapsed;
            if (!IsAscending)
                RefreshPresentation();
        }

        if (Activity == CombatActivity.Recovering)
        {
            float missing = CombatantState.MaximumStamina - CombatantState.Stamina;
            float rate = CombatantState.GetStat(CombatStat.StaminaRegeneration);
            float recoverySeconds = missing <= 0f ? 0f : rate > 0f ? Mathf.Min(missing / rate, seconds) : seconds;
            m_CombatResolver.Regenerate(CombatantState, recoverySeconds, CombatActivity.Recovering);
            seconds -= recoverySeconds;
            if (CombatantState.Stamina >= CombatantState.MaximumStamina)
            {
                SetActivity(CombatActivity.Normal);
                m_HeroManager?.TryPlayQuip(this, QuipTrigger.OnRecovered);
            }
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
        if (resting)
            CancelPendingCast();
    }

    internal void CancelPendingCast()
    {
        PendingCast cast = pendingCast;
        pendingCast = null;
        if (cast != null)
            CancelCast(cast);
    }

    private void SetActivity(CombatActivity activity)
    {
        if (Activity == activity)
            return;

        Activity = activity;
        RefreshPresentation();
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
        introEndsAt = Time.timeAsDouble + 1.5;

        InitializeActorData(initialLevel);
        if (!IsAlive)
            throw new InvalidOperationException("Actor must start with positive health.");
        StartCoroutine(BusyCooldown(1f * (int)UnityEngine.Random.Range(1f, 5f)));
        IsInitialized = true;
        if (TryGetComponent(out presentation))
            presentation.Bind(this);
    }

    protected virtual void InitializeActorData(int initialLevel) { }
    protected virtual void AdvanceActorEffects(float seconds) { }
    protected virtual void ReleaseActorEffects() { }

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
        ReleaseActorEffects();
        StopAllCoroutines();
        abilityCooldowns.Clear();
        pendingCast = null;
        recoveryUntil = 0;
        ascendingRemaining = 0f;
        m_Busy = false;
        Activity = CombatActivity.Normal;
        if (TryGetComponent(out StatusEffectHandler statuses))
            statuses.ClearStatuses();
        if (TryGetComponent(out HeroBuffHandler buffs))
            buffs.ClearBuffs();
        ReleaseAbilities();
    }

    public virtual void CastAbility()
    {
        if (!IsInitialized || !IsAlive || IsIntroducing || Activity != CombatActivity.Normal || IsAscending || IsDialogueActive ||
            m_Busy || pendingCast != null || castTime < recoveryUntil)
            return;

        float attackSpeed = CombatantState.GetStat(CombatStat.AttackSpeed);
        if (attackSpeed <= 0f)
            return;

        foreach (var ability in m_Abilities)
        {
            List<Actor> targets = ability.LockTargets(out var piercingSources);
            if (targets == null)
                continue;

            float actionTime = 1f / Mathf.Max(.01f, attackSpeed);
            float staminaBefore = CombatantState.Stamina;
            CastAnimation = ability.animation;
            recoveryUntil = castTime + actionTime + 1f;
            EncounterLog.Cast(this, ability, targets.Count == 1 ? targets[0] : null);
            SpendStamina(ability.StaminaCost);
            pendingCast = new PendingCast(ability, targets, piercingSources, castTime + BaseWindupSeconds * actionTime,
                staminaBefore - CombatantState.Stamina);
            SetCooldown(ability, ability.CooldownSeconds * actionTime + 1f);
            RefreshPresentation();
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
                var miss = new DamageObject(this, target, 0f, false, DamageOutcome.Miss, damageType);
                EncounterLog.Damage(miss, cast.Ability);
                CombatEvents.DamageResolved.PublishSafely(miss, Debug.LogException);
            }

        if (IsAlive && surviving.Count > 0)
        {
            cast.Ability.ResolveEffect(surviving, cast.PiercingSources);
            m_HeroManager?.TryPlayQuip(this, QuipTrigger.OnAbilityUsed);
        }
    }

    private void CancelCast(PendingCast cast)
    {
        EncounterLog.Cast(this, cast.Ability, null, interrupted: true);
        recoveryUntil = castTime;
        SetCooldown(cast.Ability, CancelledCooldownSeconds);
        m_CombatResolver.RestoreStamina(CombatantState, cast.PaidStamina * .5f);
        RefreshPresentation();
        ResourcesChanged?.Invoke();
    }

    IEnumerator BusyCooldown(float cooldown = 1f)
    {
        m_Busy = true;
        yield return new WaitForSeconds(cooldown);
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
        RefreshPresentation();
    }

    public float TakeDamage(DamageInfo damage)
    {
        if (CanReceiveAbilityEffects && damage != null && damage.Target == this)
        {
            Actor attacker = damage.Attacker;
            DamageResult result = m_CombatResolver.Damage(new DamageRequest(
                attacker != null ? attacker.GetCombatantState() : null, CombatantState, damage.DamageAmount,
                damage.CritChance, damage.CritMultiplier, damage.DamageType, damage.CanBeDodged, damage.FixedAmount,
                damage.MinimumAmount));

            if (result.Amount > 0f && this is Enemy enemy && attacker is Hero hero)
                enemy.RecordHeroDamage(hero);

            if (result.Amount > 0f)
                m_GameManager?.RecordHeroDamage(attacker, this, result.Amount);

            if (result.Killed)
                BeforeDeathTeardown();

            DamageObject damageObject = new DamageObject(damage.Attacker, damage.Target, result.Amount,
                result.Critical, result.Outcome, damage.DamageType);
            if (result.Killed && pendingCast != null)
                EncounterLog.Cast(this, pendingCast.Ability, null, interrupted: true);
            EncounterLog.Damage(damageObject, damage.Ability, result.Killed, damage.StatusEffect);
            if (result.Killed)
            {
                RetireCombat();
                RefreshPresentation();
                gameObject.AddComponent<PresentationExpiry>().Schedule(5f);
                Die(damage);
            }
            else if (result.Outcome == DamageOutcome.Hit && presentation != null)
                presentation.PlayHit();
            ResourcesChanged?.Invoke();

            CombatEvents.DamageResolved.PublishSafely(damageObject, Debug.LogException);
            return result.Amount;
        }
        return 0f;
    }

    internal float RestoreCastResources(float health, float stamina) =>
        CanReceiveAbilityEffects ? RestoreResources(health, stamina) : 0f;

    internal void RestoreTarotHealth(float health)
    {
        if (IsAlive)
            RestoreResources(health, 0f);
    }

    private float RestoreResources(float health, float stamina)
    {
        float staminaBefore = CombatantState.Stamina;
        float appliedHealing = m_CombatResolver.RestoreHealth(CombatantState, health);
        m_CombatResolver.RestoreStamina(CombatantState, stamina);
        if (appliedHealing > 0f || CombatantState.Stamina != staminaBefore)
            ResourcesChanged?.Invoke();
        if (appliedHealing > 0f)
            CombatEvents.PublishHealing(new HealInfo(this, this, appliedHealing, 0f, 1f, false));
        return appliedHealing;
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
        {
            SetActivity(CombatActivity.Recovering);
            EncounterLog.Add(EncounterEvent.Recovery, null, this);
            m_HeroManager?.TryPlayQuip(this, QuipTrigger.OnRecovery);
        }
    }

    protected virtual void BeforeDeathTeardown() { }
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
        CombatStats combatStats = CombatantStateFactory.ToCombatStats(stats);
        float health = LevelUpRestoration.Calculate(CombatantState.Health,
            CombatantState.GetStat(CombatStat.MaximumHealth, combatStats));
        float stamina = LevelUpRestoration.Calculate(CombatantState.Stamina,
            CombatantState.GetStat(CombatStat.MaximumStamina, combatStats));
        CombatantState.UpdateBaseStatsAndResources(combatStats, health, stamina);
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
        snapshot.s_MaximumHealth = Get(CombatStat.MaximumHealth);
        snapshot.s_ArcaneEfficiency = Get(CombatStat.ArcanePower);
        snapshot.s_HolyPower = Get(CombatStat.HolyPower);
        snapshot.s_ItemDropChance = Get(CombatStat.Discovery);
        snapshot.Luck = Get(CombatStat.Luck);
        snapshot.s_MaximumStamina = Get(CombatStat.MaximumStamina);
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

    internal bool IsCasting => castTime < recoveryUntil;
    internal AbilityAnimation CastAnimation { get; private set; }

    private void RefreshPresentation()
    {
        if (presentation != null)
            presentation.Refresh();
    }

}
}
