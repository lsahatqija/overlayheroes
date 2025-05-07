using UnityEngine;

public class DamageInfo
{
    public Actor Attacker; // Hero or Enemy dealing damage
    public Actor Target;   // Hero or Enemy receiving damage
    public float DamageAmount;
    public float CritChance;
    public float CritMultiplier;
    public float ArmorPenetration;
    public DamageType DamageType; // Physical, Fire, Poison, etc.
    public bool CanBeDodged;

    public DamageInfo(Actor attacker, Actor target, float damage, float critChance, float critMult, float armorPen, DamageType damageType, bool canBeDodged = true)
    {
        Attacker = attacker;
        Target = target;
        DamageAmount = damage;
        CritChance = critChance;
        CritMultiplier = critMult;
        ArmorPenetration = armorPen;
        DamageType = damageType;
        CanBeDodged = canBeDodged;
    }
}

public enum DamageType
{
    Physical,
    Magic,
    Holy,
    Burn,
    Poison,
    Freeze,
    Shock,
    Curse,
    Bleed
}