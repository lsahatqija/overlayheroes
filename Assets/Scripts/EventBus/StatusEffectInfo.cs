using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class StatusEffectInfo
{
    public Actor Caster;      // Who applied the effect
    public Actor Target;      // Who is affected
    public StatusEffectType EffectType;
    public float Duration;         // How long it lasts
    public float TickInterval;     // How often damage/effects occur
    public float Magnitude;        // How strong the effect is
    public float Buildup;

    public StatusEffectInfo(Actor caster, Actor target, StatusEffectType effectType, float magnitude, float duration, float tickInterval, float buildup)
    {
        Caster = caster;
        Target = target;
        EffectType = effectType;
        Magnitude = magnitude;
        Duration = duration;
        TickInterval = tickInterval;
        Buildup = buildup;
    }
}

public enum StatusEffectType
{
    None,
    Poison,
    Freeze,
    Curse,
    Bleed
}
}
