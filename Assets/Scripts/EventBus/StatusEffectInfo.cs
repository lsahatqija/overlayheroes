using UnityEngine;

public class StatusEffectInfo
{
    public GameObject Caster;      // Who applied the effect
    public GameObject Target;      // Who is affected
    public string EffectType;      // Burn, Poison, Freeze, etc.
    public float Duration;         // How long it lasts
    public float TickInterval;     // How often damage/effects occur
    public float Magnitude;        // How strong the effect is

    public StatusEffectInfo(GameObject caster, GameObject target, string effectType, float duration, float tickInterval, float magnitude)
    {
        Caster = caster;
        Target = target;
        EffectType = effectType;
        Duration = duration;
        TickInterval = tickInterval;
        Magnitude = magnitude;
    }
}
