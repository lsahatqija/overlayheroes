using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class DamageInfo
{
    public Actor Attacker; // Hero or Enemy dealing damage
    public Actor Target;   // Hero or Enemy receiving damage
    public float DamageAmount;
    public float CritChance;
    public float CritMultiplier;
    public DamageType DamageType; // Physical, Fire, Poison, etc.
    public bool CanBeDodged;
    internal bool FixedAmount;
    internal float MinimumAmount;
    internal Ability Ability;
    internal StatusEffectInfo StatusEffect;

    public DamageInfo(Actor attacker, Actor target, float damage, float critChance, float critMult, DamageType damageType, bool canBeDodged = true)
    {
        Attacker = attacker;
        Target = target;
        DamageAmount = damage;
        CritChance = critChance;
        CritMultiplier = critMult;
        DamageType = damageType;
        CanBeDodged = canBeDodged;
    }
}

}
