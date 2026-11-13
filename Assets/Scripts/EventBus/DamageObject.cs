using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class DamageObject
{
    public Actor Attacker; // Hero or Enemy dealing damage
    public Actor Target;   // Hero or Enemy receiving damage
    public float DamageAmount;
    public bool Crit; // Indicates if the damage was a critical hit
    public bool Miss; // Indicates if the attack missed
    public DamageType DamageType; // Physical, Fire, Poison, etc.

    public DamageObject(Actor attacker, Actor target, float damage, bool crit, bool miss, DamageType damageType)
    {
        Attacker = attacker;
        Target = target;
        DamageAmount = damage;
        Crit = crit;
        Miss = miss;
        DamageType = damageType;
    }
}
}
