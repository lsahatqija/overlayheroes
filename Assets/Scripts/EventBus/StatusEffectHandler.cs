using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class StatusEffectHandler : MonoBehaviour
{
    private Dictionary<StatusEffectType, Coroutine> activeEffects = new Dictionary<StatusEffectType, Coroutine>();

    public float m_PoisonMeter { get; private set; }
    public float m_FreezeMeter { get; private set; }
    public float m_CurseMeter { get; private set; }
    public float m_BleedMeter { get; private set; }

    private float m_DecayRate = 1f;

    private Actor self;

    private void Start()
    {
        TryGetComponent(out self);
    }

    private void OnEnable()
    {
        EventBus.Subscribe(GameEvent.StatusEffectApplied, ApplyMeter);
        GetComponentInChildren<StatusCanvas>().InitializeCanvas(this);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe(GameEvent.StatusEffectApplied, ApplyMeter);
    }

    private void Update()
    {
        // Decay current status effect build up if not active
        if (!activeEffects.ContainsKey(StatusEffectType.Poison))
            m_PoisonMeter = Mathf.Max(0, m_PoisonMeter - m_DecayRate * Time.deltaTime);

        if (!activeEffects.ContainsKey(StatusEffectType.Freeze))
            m_FreezeMeter = Mathf.Max(0, m_FreezeMeter - m_DecayRate * Time.deltaTime);
        
        if (!activeEffects.ContainsKey(StatusEffectType.Curse))
            m_CurseMeter = Mathf.Max(0, m_CurseMeter - m_DecayRate * Time.deltaTime);
        
        if (!activeEffects.ContainsKey(StatusEffectType.Bleed))
            m_BleedMeter = Mathf.Max(0, m_BleedMeter - m_DecayRate * Time.deltaTime);
    }

    private void ApplyMeter(object parameter)
    {
        StatusEffectInfo effect = parameter as StatusEffectInfo;

        if (effect == null)
            return;

        if (effect.Target != self)
            return;

        if (effect.EffectType == StatusEffectType.None)
            return;

        Logging.Instance.Log($"Applying Status Effect Meter of type {effect.EffectType.ToString()} and intensity {effect.Buildup} to {gameObject.name}.", LoggingLevel.Verbose);

        switch (effect.EffectType)
        {
            case StatusEffectType.Poison:
                m_PoisonMeter += effect.Buildup * (100f - self.m_CurrentActorStats.s_ResistancePoison) * .01f;
                if (m_PoisonMeter >= 100f)
                    ApplyEffect(effect);
                break;
            case StatusEffectType.Freeze:
                m_FreezeMeter += effect.Buildup * (100f - self.m_CurrentActorStats.s_ResistanceFreeze) * .01f;
                if (m_FreezeMeter >= 100f)
                    ApplyEffect(effect);
                break;
            case StatusEffectType.Curse:
                m_CurseMeter += effect.Buildup * (100f - self.m_CurrentActorStats.s_ResistanceCurse) * .01f;
                if (m_CurseMeter >= 100f)
                    ApplyEffect(effect);
                break;
            case StatusEffectType.Bleed:
                m_BleedMeter += effect.Buildup * (100f - self.m_CurrentActorStats.s_ResistanceBleed) * .01f;
                if (m_BleedMeter >= 100f)
                    ApplyEffect(effect);
                break;
        }
    }

    private void ApplyEffect(object parameter)
    {
        if (self == null)
            TryGetComponent(out self);

        StatusEffectInfo effect = parameter as StatusEffectInfo;
        if (effect != null && effect.Target == self)
        {
            Logging.Instance.Log($"{gameObject.name} is affected by {effect.EffectType} for {effect.Duration} seconds.", LoggingLevel.Verbose);

            // Current implementation allows multiple effects of the same type to stack in duration and magnitude.
            // Uncomment the following lines to prevent stacking and replace existing effects instead.
            if (activeEffects.ContainsKey(effect.EffectType))
            {
                StopCoroutine(activeEffects[effect.EffectType]); // Replace existing effect
            }

            EventBus.Publish(GameEvent.StatusEffectActivated, effect);
            Coroutine effectRoutine = StartCoroutine(HandleEffect(effect));
            activeEffects[effect.EffectType] = effectRoutine;
        }
    }

    private IEnumerator HandleEffect(StatusEffectInfo effect)
    {
        float elapsedTime = 0f;

        ProcessEffect(effect);
        while (elapsedTime < effect.Duration)
        {
            yield return new WaitForSeconds(effect.TickInterval);
            ProcessEffectTick(effect);
            elapsedTime += effect.TickInterval;
        }

        EndEffect(effect);
        Logging.Instance.Log($"{gameObject.name} is no longer affected by {effect.EffectType}.", LoggingLevel.Verbose);
        EventBus.Publish(GameEvent.StatusEffectExpired, effect);
        activeEffects.Remove(effect.EffectType);
    }

    private void ProcessEffect(StatusEffectInfo effect)
    {
        switch (effect.EffectType)
        {
            case StatusEffectType.Poison:
                ApplyPoison(effect);
                break;
            case StatusEffectType.Freeze:
                ApplyFreeze(effect);
                break;
            case StatusEffectType.Curse:
                ApplyCurse(effect);
                break;
            case StatusEffectType.Bleed:
                ApplyBleed(effect);
                break;
        }
    }

    private void ProcessEffectTick(StatusEffectInfo effect)
    {
        switch (effect.EffectType)
        {
            case StatusEffectType.Poison:
                PoisonTick(effect);
                break;
            case StatusEffectType.Freeze:
                FreezeTick(effect);
                break;
            case StatusEffectType.Curse:
                CurseTick(effect);
                break;
            case StatusEffectType.Bleed:
                BleedTick(effect);
                break;
        }
    }
    private void EndEffect(StatusEffectInfo effect)
    {
        switch (effect.EffectType)
        {
            case StatusEffectType.Poison:
                EndPoison(effect);
                break;
            case StatusEffectType.Freeze:
                EndFreeze(effect);
                break;
            case StatusEffectType.Curse:
                EndCurse(effect);
                break;
            case StatusEffectType.Bleed:
                EndBleed(effect);
                break;
        }
    }

    private void ApplyPoison(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} becomes poisoned!", LoggingLevel.Verbose);
        self.m_CurrentActorStats.s_AttackDamage *= 0.75f; // Reduce damage output by 25%
        self.m_CurrentActorStats.s_StaminaRegeneration *= 0.5f; // Reduce stamina regeneration by 50%
        m_PoisonMeter = 0f; // Reset poison meter
    }
    private void PoisonTick(StatusEffectInfo effect)
    {
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, DamageType.Poison, false));
        self.ProcessStamina(effect.Magnitude * .25f);   // deal stamina damage as well
    }
    private void EndPoison(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"Poison effect on {effect.Target.name} has ended", LoggingLevel.Verbose);
        self.m_CurrentActorStats.s_AttackDamage /= 0.75f; // Reset damage output
        self.m_CurrentActorStats.s_StaminaRegeneration /= 0.5f; // Reset stamina regeneration
    }

    private void ApplyFreeze(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is Frozen!", LoggingLevel.Verbose);
        self.m_CurrentActorStats.s_AttackSpeed *= 0.1f; // Reduce attack speed by 50%
        self.m_CurrentActorStats.s_DodgeChance *= 0.1f; // Reduce dodge chance by 50%
        self.m_CurrentActorStats.s_PhysicalResistance *= .5f; // Reduce physical damage resistance by 50%
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, DamageType.Freeze, false));
        m_FreezeMeter = 0f; // Reset freeze meter
    }
    private void FreezeTick(StatusEffectInfo effect)
    {
        //self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, DamageType.Freeze, false));
    }
    private void EndFreeze(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is Frozen!", LoggingLevel.Verbose);
        self.m_CurrentActorStats.s_AttackSpeed /= 0.1f; // Restore attack speed
        self.m_CurrentActorStats.s_DodgeChance /= 0.1f; // Restore dodge chance
        self.m_CurrentActorStats.s_PhysicalResistance /= .5f; // Restore physical damage resistance
    }

    private void ApplyCurse(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is Cursed", LoggingLevel.Verbose);
        self.m_CurrentActorStats.s_ArcaneResistance *= 0.5f; // Reduce magic damage resistance by 50%
        self.m_CurrentActorStats.s_MiracleResistance *= 0.5f; // Reduce holy damage resistance by 50%
        self.m_CurrentActorStats.s_MiracleEfficiency *= 0.5f; // Reduce healing efficiency by 50%
        m_CurseMeter = 0f; // Reset curse meter
    }
    private void CurseTick(StatusEffectInfo effect)
    {
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, DamageType.Curse, false));
    }
    private void EndCurse(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is no longer Cursed", LoggingLevel.Verbose);
        self.m_CurrentActorStats.s_ArcaneResistance /= 0.5f; // Reduce magic damage resistance by 50%
        self.m_CurrentActorStats.s_MiracleResistance /= 0.5f; // Reduce holy damage resistance by 50%
        self.m_CurrentActorStats.s_MiracleEfficiency /= 0.5f; // Restore healing efficiency
    }

    private void ApplyBleed(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is Bleeding", LoggingLevel.Verbose);
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, self.m_CurrentActorStats.s_MaximumHealth * .15f, 0f, 1f, DamageType.Bleed, false));
        self.m_CurrentActorStats.s_MiracleEfficiency *= 0.5f; // Reduce healing efficiency by 50%
        self.m_CurrentActorStats.s_HealthRegeneration *= 0.5f; // Reduce health regeneration by 50%
        m_BleedMeter = 0f; // Reset bleed meter
    }
    private void BleedTick(StatusEffectInfo effect)
    {
        // damage is percentage based, so Magnitude is a percentage of max health per tick
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, self.m_CurrentActorStats.s_MaximumHealth * effect.Magnitude * .01f, 0f, 1f, DamageType.Bleed, false));
    }
    private void EndBleed(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is no longer Bleeding", LoggingLevel.Verbose);
        self.m_CurrentActorStats.s_MiracleEfficiency /= 0.5f; // Restore healing efficiency
        self.m_CurrentActorStats.s_HealthRegeneration /= 0.5f; // Restore health regeneration
    }
}
}
