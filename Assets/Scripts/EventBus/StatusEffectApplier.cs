using UnityEngine;

public class StatusEffectApplier
{
    public void ApplyStatusEffect(Actor caster, Actor target, StatusEffectType effectType, float duration, float tickInterval, float magnitude)
    {
        StatusEffectInfo effect = new StatusEffectInfo(caster, target, effectType, duration, tickInterval, magnitude);
        EventBus.Publish(GameEvent.StatusEffectApplied, effect);
    }
}
