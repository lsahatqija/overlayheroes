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

    private void ApplyEffect(object parameter)
    {
        StatusEffectInfo effect = parameter as StatusEffectInfo;
        if (effect != null && effect.Target == this.gameObject)
        {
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
                case StatusEffectType.Bleed:
                    m_BleedMeter += effect.Magnitude;
                    break;
                case StatusEffectType.Curse:
                    m_CurseMeter += effect.Magnitude;
                    break;
                default:
                    Debug.LogError($"Unknown status effect type: {effect.EffectType}");
                    break;
            }

            Debug.Log($"{gameObject.name} is affected by {effect.EffectType} for {effect.Duration} seconds.");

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

        while (elapsedTime < effect.Duration)
        {
            yield return new WaitForSeconds(effect.TickInterval);
            ProcessEffect(effect);
            elapsedTime += effect.TickInterval;
        }

        Debug.Log($"{gameObject.name} is no longer affected by {effect.EffectType}.");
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

    private void ApplyBurn(StatusEffectInfo effect)
    {
        Debug.Log($"{effect.Target.name} takes {effect.Magnitude} Burn damage.");
        EventBus.Publish(GameEvent.HeroDamaged, new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, 1f, DamageType.Burn));
    }

    private void ApplyPoison(StatusEffectInfo effect)
    {
        Debug.Log($"{effect.Target.name} takes {effect.Magnitude} Poison damage and Weakness debuff.");
        EventBus.Publish(GameEvent.HeroDamaged, new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, 1f, DamageType.Poison));
        // Reduce damage output by 10%
    }

    private void ApplyFreeze(StatusEffectInfo effect)
    {
        Debug.Log($"{effect.Target.name} is Frozen and loses turn.");
        EventBus.Publish(GameEvent.HeroDamaged, new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, 1f, DamageType.Freeze));
        // Disable actions for duration
    }

    private void ApplyShock(StatusEffectInfo effect)
    {
        Debug.Log($"{effect.Target.name} is Shocked, lowering evasion and taking {effect.Magnitude} damage.");
        EventBus.Publish(GameEvent.HeroDamaged, new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, 1f, DamageType.Shock));
        // Reduce evasion
    }

    private void ApplyCurse(StatusEffectInfo effect)
    {
        Debug.Log($"{effect.Target.name} is Cursed, reducing healing received.");
        EventBus.Publish(GameEvent.HeroDamaged, new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, 1f, DamageType.Curse));
        // Reduce healing effectiveness
    }

    private void ApplyBleed(StatusEffectInfo effect)
    {
        Debug.Log($"{effect.Target.name} is Bleeding, taking {effect.Magnitude} physical damage.");
        EventBus.Publish(GameEvent.HeroDamaged, new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, 1f, 1f, 1f, DamageType.Bleed));
    }
}
