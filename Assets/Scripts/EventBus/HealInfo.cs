using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class HealInfo
{
    public Actor Healer; // Hero or Enemy dealing damage
    public Actor Target;   // Hero or Enemy receiving damage
    public float HealAmount;
    public float CritChance;
    public float CritMultiplier;

    public HealInfo(Actor attacker, Actor target, float heal, float critChance, float critMult)
    {
        Healer = attacker;
        Target = target;
        HealAmount = heal;
        CritChance = critChance;
        CritMultiplier = critMult;
    }
}
}
