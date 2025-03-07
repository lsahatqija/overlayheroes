using UnityEngine;

public class BuffApplier
{
    public void ApplyBuff(GameObject caster, GameObject target, string buffType, float duration, float magnitude)
    {
        BuffInfo buff = new BuffInfo(caster, target, buffType, duration, magnitude);
        EventBus.Publish(GameEvent.BuffApplied, buff);
    }
}
