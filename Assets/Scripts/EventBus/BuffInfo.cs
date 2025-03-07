using UnityEngine;

public class BuffInfo
{
    public GameObject Caster;  // The hero or enemy casting the buff
    public GameObject Target;  // The recipient of the buff
    public string BuffType;    // "Strength", "Defense", "Regeneration", etc.
    public float Duration;     // Duration of the buff in seconds
    public float Magnitude;    // How strong the buff is

    public BuffInfo(GameObject caster, GameObject target, string buffType, float duration, float magnitude)
    {
        Caster = caster;
        Target = target;
        BuffType = buffType;
        Duration = duration;
        Magnitude = magnitude;
    }
}
