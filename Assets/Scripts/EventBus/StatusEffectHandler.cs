using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StatusEffectHandler : MonoBehaviour
{
    private Dictionary<string, Coroutine> activeEffects = new Dictionary<string, Coroutine>();

    private void OnEnable()
    {
        EventBus.Subscribe(GameEvent.StatusEffectApplied, ApplyEffect);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe(GameEvent.StatusEffectApplied, ApplyEffect);
    }

    private void ApplyEffect(object parameter)
    {
        StatusEffectInfo effect = parameter as StatusEffectInfo;
        if (effect != null && effect.Target == this.gameObject)
        {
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
            case "Burn":
                ApplyBurn(effect);
                break;
            case "Poison":
                ApplyPoison(effect);
                break;
            case "Freeze":
                ApplyFreeze(effect);
                break;
            case "Shock":
                ApplyShock(effect);
                break;
            case "Curse":
                ApplyCurse(effect);
                break;
            case "Bleed":
                ApplyBleed(effect);
                break;
        }
    }

    private void ApplyBurn(StatusEffectInfo effect)
    {
        Debug.Log($"{effect.Target.name} takes {effect.Magnitude} Burn damage.");
        EventBus.Publish(GameEvent.HeroDamaged, new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, false, "Fire"));
    }

    private void ApplyPoison(StatusEffectInfo effect)
    {
        Debug.Log($"{effect.Target.name} takes {effect.Magnitude} Poison damage and Weakness debuff.");
        EventBus.Publish(GameEvent.HeroDamaged, new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, false, "Poison"));
        // Reduce damage output by 10%
    }

    private void ApplyFreeze(StatusEffectInfo effect)
    {
        Debug.Log($"{effect.Target.name} is Frozen and loses turn.");
        // Disable actions for duration
    }

    private void ApplyShock(StatusEffectInfo effect)
    {
        Debug.Log($"{effect.Target.name} is Shocked, lowering evasion and taking {effect.Magnitude} damage.");
        EventBus.Publish(GameEvent.HeroDamaged, new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, false, "Electric"));
        // Reduce evasion
    }

    private void ApplyCurse(StatusEffectInfo effect)
    {
        Debug.Log($"{effect.Target.name} is Cursed, reducing healing received.");
        // Reduce healing effectiveness
    }

    private void ApplyBleed(StatusEffectInfo effect)
    {
        Debug.Log($"{effect.Target.name} is Bleeding, taking {effect.Magnitude} physical damage.");
        EventBus.Publish(GameEvent.HeroDamaged, new DamageInfo(effect.Caster, effect.Target, effect.Magnitude, false, "Physical"));
    }
}
