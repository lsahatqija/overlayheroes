using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class BuffApplier
{
    public void ApplyBuff(Actor caster, Actor target, BuffType buffType, float duration, float magnitude)
    {
        BuffInfo buff = new BuffInfo(caster, target, buffType, duration, magnitude);
        EventBus.Publish(GameEvent.BuffApplied, buff);
    }
}
}
