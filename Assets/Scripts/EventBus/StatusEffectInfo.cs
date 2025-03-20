using UnityEngine;

public class StatusEffectInfo
{
    public Actor Caster;      // Who applied the effect
    public Actor Target;      // Who is affected
    public StatusEffectType EffectType;      // Burn, Poison, Freeze, etc.
    public float Duration;         // How long it lasts
    public float TickInterval;     // How often damage/effects occur
    public float Magnitude;        // How strong the effect is

    public StatusEffectInfo(Actor caster, Actor target, StatusEffectType effectType, float duration, float tickInterval, float magnitude)
    {
        Caster = caster;
        Target = target;
        EffectType = effectType;
        Duration = duration;
        TickInterval = tickInterval;
        Magnitude = magnitude;
    }
}

public enum StatusEffectType
{
    Burn,
    Poison,
    Freeze,
    Shock,
    Curse,
    Bleed
}