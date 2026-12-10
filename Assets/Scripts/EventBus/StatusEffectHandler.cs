using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using OverlayHeroes.Combat;

namespace OverlayHeroes.Runtime
{

public class StatusEffectHandler : MonoBehaviour
{
    public event Action MetersChanged;
    private readonly Dictionary<StatusEffectType, ActiveStatus> activeEffects = new Dictionary<StatusEffectType, ActiveStatus>();
    public bool HasAnyActiveStatus => activeEffects.Count > 0;
    public bool HasActiveStatus(StatusEffectType type) => activeEffects.ContainsKey(type);

    public float m_PoisonMeter { get; private set; }
    public float m_FreezeMeter { get; private set; }
    public float m_CurseMeter { get; private set; }
    public float m_BleedMeter { get; private set; }

    private float m_DecayRate = 1f;

    private Actor self;

    private void Awake()
    {
        TryGetComponent(out self);
    }

    private void OnEnable()
    {
        GetComponentInChildren<StatusCanvas>()?.InitializeCanvas(this);
    }

    private void OnDestroy() => ClearStatuses();

    internal void ClearStatuses()
    {
        StopAllCoroutines();
        foreach (ActiveStatus status in activeEffects.Values)
            status.Dispose();
        activeEffects.Clear();
        m_PoisonMeter = m_FreezeMeter = m_CurseMeter = m_BleedMeter = 0f;
    }

    private void Update()
    {
        if (self == null || !self.IsAlive || self.IsDialogueActive)
            return;

        float poison = m_PoisonMeter;
        float freeze = m_FreezeMeter;
        float curse = m_CurseMeter;
        float bleed = m_BleedMeter;
        // Decay current status effect build up if not active
        if (!activeEffects.ContainsKey(StatusEffectType.Poison))
            m_PoisonMeter = Mathf.Max(0, m_PoisonMeter - m_DecayRate * Time.deltaTime);

        if (!activeEffects.ContainsKey(StatusEffectType.Freeze))
            m_FreezeMeter = Mathf.Max(0, m_FreezeMeter - m_DecayRate * Time.deltaTime);
        
        if (!activeEffects.ContainsKey(StatusEffectType.Curse))
            m_CurseMeter = Mathf.Max(0, m_CurseMeter - m_DecayRate * Time.deltaTime);
        
        if (!activeEffects.ContainsKey(StatusEffectType.Bleed))
            m_BleedMeter = Mathf.Max(0, m_BleedMeter - m_DecayRate * Time.deltaTime);

        if (!Mathf.Approximately(poison, m_PoisonMeter) || !Mathf.Approximately(freeze, m_FreezeMeter)
            || !Mathf.Approximately(curse, m_CurseMeter) || !Mathf.Approximately(bleed, m_BleedMeter))
            MetersChanged?.Invoke();
    }

    public void ApplyMeter(StatusEffectInfo effect)
    {
        if (effect == null)
            return;

        if (self == null || effect.Target != self || !self.CanReceiveAbilityEffects)
            return;

        if (effect.EffectType == StatusEffectType.None)
            return;

        Logging.Instance.Log($"Applying Status Effect Meter of type {effect.EffectType.ToString()} and intensity {effect.Buildup} to {gameObject.name}.", LoggingLevel.Verbose);

        float resistance = self.GetCombatantState().Resistance(ToDamageType(effect.EffectType));
        int stacks = activeEffects.TryGetValue(effect.EffectType, out ActiveStatus active) ? active.Stacks : 0;
        float buildup = effect.Buildup * (1f - StatCurves.BuildupReduction(resistance * Mathf.Pow(1.1f, stacks)));
        float threshold = 100f * Mathf.Pow(1.25f, stacks);

        switch (effect.EffectType)
        {
            case StatusEffectType.Poison:
                m_PoisonMeter += buildup;
                if (m_PoisonMeter >= threshold)
                    ApplyEffect(effect);
                else
                    EncounterLog.StatusBuildup(effect, m_PoisonMeter / threshold, buildup);
                break;
            case StatusEffectType.Freeze:
                m_FreezeMeter += buildup;
                if (m_FreezeMeter >= threshold)
                    ApplyEffect(effect);
                else
                    EncounterLog.StatusBuildup(effect, m_FreezeMeter / threshold, buildup);
                break;
            case StatusEffectType.Curse:
                m_CurseMeter += buildup;
                if (m_CurseMeter >= threshold)
                    ApplyEffect(effect);
                else
                    EncounterLog.StatusBuildup(effect, m_CurseMeter / threshold, buildup);
                break;
            case StatusEffectType.Bleed:
                m_BleedMeter += buildup;
                if (m_BleedMeter >= threshold)
                    ApplyEffect(effect);
                else
                    EncounterLog.StatusBuildup(effect, m_BleedMeter / threshold, buildup);
                break;
        }
        MetersChanged?.Invoke();
    }

    private void ApplyEffect(StatusEffectInfo effect)
    {
        if (self == null)
            TryGetComponent(out self);

        if (effect != null && effect.Target == self)
        {
            Logging.Instance.Log($"{gameObject.name} is affected by {effect.EffectType} for {effect.Duration} seconds.", LoggingLevel.Verbose);

            int stacks = 1;
            if (activeEffects.TryGetValue(effect.EffectType, out ActiveStatus existing))
            {
                if (effect.EffectType != StatusEffectType.Freeze)
                    stacks = existing.Stacks + 1;
                StopCoroutine(existing.Routine);
                existing.Dispose();
            }

            effect.Magnitude *= DiminishingStackMultiplier(stacks, effect.DiminishingDamageFactor);
            effect.AppliedStacks = stacks;
            CombatEvents.StatusActivated.Publish(effect);
            if (!self.IsAlive)
                return;
            var status = new ActiveStatus(stacks);
            activeEffects[effect.EffectType] = status;
            status.Routine = StartCoroutine(HandleEffect(effect, status));
        }
    }

    private IEnumerator HandleEffect(StatusEffectInfo effect, ActiveStatus status)
    {
        float elapsedTime = 0f;

        ProcessEffect(effect, status);
        if (!self.IsAlive)
            yield break;
        while (elapsedTime < effect.Duration)
        {
            float tickDelay = effect.EffectType == StatusEffectType.Bleed
                ? Mathf.Min(effect.TickInterval, effect.Duration - elapsedTime) : effect.TickInterval;
            float remaining = tickDelay;
            do
            {
                yield return null;
                if (!self.IsDialogueActive)
                    remaining -= Time.deltaTime;
            } while (remaining > 0f || self.IsDialogueActive);
            elapsedTime += tickDelay;
            if (tickDelay >= effect.TickInterval)
                ProcessEffectTick(effect, status, elapsedTime);
            if (!self.IsAlive)
                yield break;
        }

        EndEffect(effect, status);
        Logging.Instance.Log($"{gameObject.name} is no longer affected by {effect.EffectType}.", LoggingLevel.Verbose);
        EncounterLog.Status(effect, expired: true);
        CombatEvents.StatusExpired.Publish(effect);
        if (activeEffects.TryGetValue(effect.EffectType, out ActiveStatus current) && ReferenceEquals(current, status))
            activeEffects.Remove(effect.EffectType);
    }

    private void ProcessEffect(StatusEffectInfo effect, ActiveStatus status)
    {
        switch (effect.EffectType)
        {
            case StatusEffectType.Poison:
                ApplyPoison(effect);
                break;
            case StatusEffectType.Freeze:
                ApplyFreeze(effect, status);
                break;
            case StatusEffectType.Curse:
                ApplyCurse(effect);
                break;
            case StatusEffectType.Bleed:
                ApplyBleed(effect);
                break;
        }
    }

    private void ProcessEffectTick(StatusEffectInfo effect, ActiveStatus status, float elapsedTime)
    {
        switch (effect.EffectType)
        {
            case StatusEffectType.Poison:
                PoisonTick(effect);
                break;
            case StatusEffectType.Freeze:
                status.FreezeSpeedModifier?.Dispose();
                float speed = .75f * Mathf.Clamp01(elapsedTime / 15f);
                status.FreezeSpeedModifier = ApplyStatusModifier(effect, CombatStat.ActionSpeedMultiplier, speed);
                break;
            case StatusEffectType.Curse:
                CurseTick(effect);
                break;
            case StatusEffectType.Bleed:
                BleedTick(effect);
                break;
        }
    }
    private void EndEffect(StatusEffectInfo effect, ActiveStatus status)
    {
        status.Dispose();
    }

    private void ApplyPoison(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} becomes poisoned!", LoggingLevel.Verbose);
        AddModifier(effect, CombatStat.AttackDamage, .75f);
        AddModifier(effect, CombatStat.StaminaRegeneration, .5f);
        m_PoisonMeter = 0f; // Reset poison meter
    }
    private void PoisonTick(StatusEffectInfo effect)
    {
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 0f, 1f, DamageType.Poison, false) { StatusEffect = effect });
        self.ProcessStamina(effect.Magnitude * .25f);   // deal stamina damage as well
    }
    private void ApplyFreeze(StatusEffectInfo effect, ActiveStatus status)
    {
        Logging.Instance.Log($"{effect.Target.name} is Frozen!", LoggingLevel.Verbose);
        status.FreezeSpeedModifier = ApplyStatusModifier(effect, CombatStat.ActionSpeedMultiplier, 0f);
        AddModifier(effect, CombatStat.DodgeChance, .1f);
        AddModifier(effect, CombatStat.PhysicalResistance, .5f);
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 0f, 1f, DamageType.Freeze, false) { StatusEffect = effect });
        m_FreezeMeter = 0f; // Reset freeze meter
    }
    private void ApplyCurse(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is Cursed", LoggingLevel.Verbose);
        AddModifier(effect, CombatStat.ArcaneResistance, .5f);
        AddModifier(effect, CombatStat.HolyResistance, .5f);
        AddModifier(effect, CombatStat.HealingEfficiency, .5f);
        m_CurseMeter = 0f; // Reset curse meter
    }
    private void CurseTick(StatusEffectInfo effect)
    {
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 0f, 1f, DamageType.Curse, false) { StatusEffect = effect });
    }
    private void ApplyBleed(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is Bleeding", LoggingLevel.Verbose);
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, self.GetCombatantState().Health * .15f, 0f, 1f, DamageType.Bleed, false) { StatusEffect = effect });
        AddModifier(effect, CombatStat.HealingEfficiency, .5f);
        AddModifier(effect, CombatStat.HealthRegeneration, .5f);
        m_BleedMeter = 0f; // Reset bleed meter
    }
    private void BleedTick(StatusEffectInfo effect)
    {
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, self.GetCombatantState().Health * effect.Magnitude * .01f, 0f, 1f, DamageType.Bleed, false) { StatusEffect = effect });
    }
    private void AddModifier(StatusEffectInfo effect, CombatStat stat, float multiplier)
    {
        if (!self.IsAlive || !activeEffects.TryGetValue(effect.EffectType, out ActiveStatus status)) return;
        status.Handles.Add(ApplyStatusModifier(effect, stat, multiplier));
    }

    private IDisposable ApplyStatusModifier(StatusEffectInfo effect, CombatStat stat, float multiplier)
    {
        string group = "status:" + effect.EffectType;
        return self.ApplyModifier(new CombatModifier(group, stat, ModifierOperation.Multiply,
            multiplier, group, ModifierStackingPolicy.Replace));
    }

    private static float DiminishingStackMultiplier(int stacks, float factor)
    {
        float total = 0f;
        float contribution = 1f;
        // Older serialized abilities stored the multiplier rather than its reciprocal.
        float falloff = factor >= 1f ? 1f / factor : Mathf.Clamp01(factor);
        for (int i = 0; i < stacks; i++)
        {
            total += contribution;
            contribution *= falloff;
        }
        return total;
    }

    private static DamageType ToDamageType(StatusEffectType type)
    {
        switch (type)
        {
            case StatusEffectType.Poison: return DamageType.Poison;
            case StatusEffectType.Freeze: return DamageType.Freeze;
            case StatusEffectType.Curse: return DamageType.Curse;
            case StatusEffectType.Bleed: return DamageType.Bleed;
            default: return DamageType.Physical;
        }
    }

    private sealed class ActiveStatus : IDisposable
    {
        public ActiveStatus(int stacks) => Stacks = stacks;
        public int Stacks { get; }
        public Coroutine Routine { get; set; }
        public IDisposable FreezeSpeedModifier { get; set; }
        public List<IDisposable> Handles { get; } = new List<IDisposable>();
        public void Dispose()
        {
            FreezeSpeedModifier?.Dispose();
            FreezeSpeedModifier = null;
            foreach (IDisposable handle in Handles) handle.Dispose();
            Handles.Clear();
        }
    }
}
}
