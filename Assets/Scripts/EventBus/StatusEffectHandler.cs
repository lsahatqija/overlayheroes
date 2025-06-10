using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StatusEffectHandler : MonoBehaviour
{
    private Dictionary<StatusEffectType, Coroutine> activeEffects = new Dictionary<StatusEffectType, Coroutine>();

    private float m_BurnMeter;
    private float m_PoisonMeter;
    private float m_FreezeMeter;
    private float m_ShockMeter;
    private float m_CurseMeter;
    private float m_BleedMeter;

    private float m_DecayRate = 1f;

    private Actor self;

    private void Start()
    {
        TryGetComponent(out self);
    }

    private void OnEnable()
    {
        EventBus.Subscribe(GameEvent.StatusEffectApplied, ApplyEffect);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe(GameEvent.StatusEffectApplied, ApplyEffect);
    }

    private void Update()
    {
        // Decay current status effect build up if not active
        if (!activeEffects.ContainsKey(StatusEffectType.Burn))
            m_BurnMeter = Mathf.Max(0, m_BurnMeter - m_DecayRate * Time.deltaTime);

        if (!activeEffects.ContainsKey(StatusEffectType.Poison))
            m_PoisonMeter = Mathf.Max(0, m_PoisonMeter - m_DecayRate * Time.deltaTime);

        if (!activeEffects.ContainsKey(StatusEffectType.Freeze))
            m_FreezeMeter = Mathf.Max(0, m_FreezeMeter - m_DecayRate * Time.deltaTime);

        if (!activeEffects.ContainsKey(StatusEffectType.Shock))
            m_ShockMeter = Mathf.Max(0, m_ShockMeter - m_DecayRate * Time.deltaTime);
        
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

        switch (effect.EffectType)
        {
            case StatusEffectType.Burn:
                m_BurnMeter += effect.Magnitude;
                break;
            case StatusEffectType.Poison:
                m_PoisonMeter += effect.Magnitude;
                break;
            case StatusEffectType.Freeze:
                m_FreezeMeter += effect.Magnitude;
                break;
            case StatusEffectType.Shock:
                m_ShockMeter += effect.Magnitude;
                break;
            case StatusEffectType.Curse:
                m_CurseMeter += effect.Magnitude;
                break;
            case StatusEffectType.Bleed:
                m_BleedMeter += effect.Magnitude;
                break;
        }

        if (m_BurnMeter >= 100)
        {
            m_BurnMeter = 0;
        }
    }

    private void ApplyEffect(object parameter)
    {
        if (self == null)
            TryGetComponent(out self);

        StatusEffectInfo effect = parameter as StatusEffectInfo;
        if (effect != null && effect.Target == self)
        {
            Logging.Instance.Log($"{gameObject.name} is affected by {effect.EffectType} for {effect.Duration} seconds.");

            if (activeEffects.ContainsKey(effect.EffectType))
            {
                StopCoroutine(activeEffects[effect.EffectType]); // Replace existing effect
            }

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
        Logging.Instance.Log($"{gameObject.name} is no longer affected by {effect.EffectType}.");
        EventBus.Publish(GameEvent.StatusEffectExpired, effect);
        activeEffects.Remove(effect.EffectType);
    }

    private void ProcessEffect(StatusEffectInfo effect)
    {
        switch (effect.EffectType)
        {
            case StatusEffectType.Burn:
                ApplyBurn(effect);
                break;
            case StatusEffectType.Poison:
                ApplyPoison(effect);
                break;
            case StatusEffectType.Freeze:
                ApplyFreeze(effect);
                break;
            case StatusEffectType.Shock:
                ApplyShock(effect);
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
            case StatusEffectType.Burn:
                BurnTick(effect);
                break;
            case StatusEffectType.Poison:
                PoisonTick(effect);
                break;
            case StatusEffectType.Freeze:
                FreezeTick(effect);
                break;
            case StatusEffectType.Shock:
                ShockTick(effect);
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
            case StatusEffectType.Burn:
                EndBurn(effect);
                break;
            case StatusEffectType.Poison:
                EndPoison(effect);
                break;
            case StatusEffectType.Freeze:
                EndFreeze(effect);
                break;
            case StatusEffectType.Shock:
                EndShock(effect);
                break;
            case StatusEffectType.Curse:
                EndCurse(effect);
                break;
            case StatusEffectType.Bleed:
                EndBleed(effect);
                break;
        }
    }

    private void ApplyBurn(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is burning!.");
    }

    private void BurnTick(StatusEffectInfo effect)
    {
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, 1f, DamageType.Burn, false));
    }

    private void EndBurn(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"Burn effect on {effect.Target.name} has ended");
    }

    private void ApplyPoison(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} becomes poisoned!");
        self.m_CurrentActorStats.s_AttackDamage *= 0.9f; // Reduce damage output by 10%
    }
    private void PoisonTick(StatusEffectInfo effect)
    {
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, 1f, DamageType.Poison, false));
    }
    private void EndPoison(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"Poison effect on {effect.Target.name} has ended");
        self.m_CurrentActorStats.s_AttackDamage /= 0.9f; // Reset damage output
    }

    private void ApplyFreeze(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is Frozen!");
        self.m_CurrentActorStats.s_AttackSpeed *= 0.5f; // Reduce attack speed by 50%
        self.m_CurrentActorStats.s_DodgeChance *= 0.5f; // Reduce dodge chance by 50%
    }

    private void FreezeTick(StatusEffectInfo effect)
    {
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, 1f, DamageType.Freeze, false));
    }
    private void EndFreeze(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is Frozen!");
        self.m_CurrentActorStats.s_AttackSpeed /= 0.5f; // Restore attack speed
        self.m_CurrentActorStats.s_DodgeChance /= 0.5f; // Restore dodge chance
    }

    private void ApplyShock(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is Shocked, impacting their Stamina!");
        self.m_CurrentActorStats.s_StaminaRegeneration *= 0.5f; // Reduce stamina regen by 50%
        self.ProcessStamina(self.m_CurrentActorStats.s_MaximumStamina * .5f); // Reduce stamina by 50%

    }
    private void ShockTick(StatusEffectInfo effect)
    {
        self.ProcessStamina(effect.Magnitude);
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, 1f, DamageType.Shock, false));
    }
    private void EndShock(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is no longer Shocked");
        self.m_CurrentActorStats.s_StaminaRegeneration /= 0.5f; // Reduce stamina regen by 50%
    }

    private void ApplyCurse(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is Cursed");
        self.m_CurrentActorStats.s_PhysicalDamageResistance *= 0.5f; // Reduce physical damage resistance by 50%
        self.m_CurrentActorStats.s_MagicDamageResistance *= 0.5f; // Reduce magic damage resistance by 50%
        self.m_CurrentActorStats.s_HolyDamageResistance *= 0.5f; // Reduce holy damage resistance by 50%
    }

    private void CurseTick(StatusEffectInfo effect)
    {
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, 1f, DamageType.Curse, false));
    }
    private void EndCurse(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is no longer Cursed");
        self.m_CurrentActorStats.s_PhysicalDamageResistance /= 0.5f; // Reduce physical damage resistance by 50%
        self.m_CurrentActorStats.s_MagicDamageResistance /= 0.5f; // Reduce magic damage resistance by 50%
        self.m_CurrentActorStats.s_HolyDamageResistance /= 0.5f; // Reduce holy damage resistance by 50%
    }

    private void ApplyBleed(StatusEffectInfo effect)
    {
        Logging.Instance.Log($"{effect.Target.name} is Bleeding");
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, self.m_CurrentActorStats.s_MaximumHealth * .15f, 1f, 1f, 1f, DamageType.Bleed, false));
        self.m_CurrentActorStats.s_HealingEfficiency *= 0.5f; // Reduce healing efficiency by 50%
    }

    private void BleedTick(StatusEffectInfo effect)
    {
        self.TakeDamage(new DamageInfo(effect.Caster, effect.Target, self.m_CurrentActorStats.s_MaximumHealth * effect.Magnitude, 1f, 1f, 1f, DamageType.Bleed, false));
    }

    private void EndBleed(StatusEffectInfo effect)
    {
        self.m_CurrentActorStats.s_HealingEfficiency /= 0.5f; // Restore healing efficiency
    }
}
