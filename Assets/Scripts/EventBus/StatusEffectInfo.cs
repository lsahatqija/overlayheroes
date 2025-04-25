using UnityEngine;

public class StatusEffectInfo
{
    public Actor Caster;      // Who applied the effect
    public Actor Target;      // Who is affected
    public StatusEffectType EffectType;      // Burn, Poison, Freeze, etc.
    public float Duration;         // How long it lasts
    public float TickInterval;     // How often damage/effects occur
    public float Magnitude;        // How strong the effect is

    public StatusEffectInfo(Actor caster, Actor target, StatusEffectType effectType, float magnitude, float duration, float tickInterval)
    {
        Caster = caster;
        Target = target;
        EffectType = effectType;
        Magnitude = magnitude;
        Duration = duration;
        TickInterval = tickInterval;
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