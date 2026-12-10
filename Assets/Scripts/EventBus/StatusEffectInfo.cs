using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class StatusEffectInfo
{
    internal const float DefaultDiminishingDamageFactor = 2f;

    public Actor Caster;      // Who applied the effect
    public Actor Target;      // Who is affected
    public StatusEffectType EffectType;
    public float Duration;         // How long it lasts
    public float TickInterval;     // How often damage/effects occur
    public float Magnitude;        // How strong the effect is
    public float Buildup;
    public float DiminishingDamageFactor;
    internal int AppliedStacks = 1;
    internal LogAbility LogAbility;
    internal LogActor LogSource;

    public StatusEffectInfo(Actor caster, Actor target, StatusEffectType effectType, float magnitude, float duration,
        float tickInterval, float buildup)
        : this(caster, target, effectType, magnitude, duration, tickInterval, buildup, DefaultDiminishingDamageFactor)
    {
    }

    public StatusEffectInfo(Actor caster, Actor target, StatusEffectType effectType, float magnitude, float duration,
        float tickInterval, float buildup, float diminishingDamageFactor)
    {
        Caster = caster;
        LogSource = new LogActor(caster);
        Target = target;
        EffectType = effectType;
        Magnitude = magnitude;
        Duration = duration;
        TickInterval = tickInterval;
        Buildup = buildup;
        DiminishingDamageFactor = diminishingDamageFactor;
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
