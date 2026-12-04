using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class StatusEffectApplier
{
    public void ApplyStatusEffect(Actor caster, Actor target, StatusEffectType effectType, float duration, float tickInterval, float magnitude, float buildup)
    {
        StatusEffectInfo effect = new StatusEffectInfo(caster, target, effectType, magnitude, duration, tickInterval, buildup);
        CombatCommands.ApplyStatus(effect);
    }
}
}
