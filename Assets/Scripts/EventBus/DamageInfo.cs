using UnityEngine;

public class DamageInfo
{
    public GameObject Attacker; // Hero or Enemy dealing damage
    public GameObject Target;   // Hero or Enemy receiving damage
    public float DamageAmount;
    public bool IsCrit;
    public string DamageType; // Physical, Fire, Poison, etc.

    public DamageInfo(GameObject attacker, GameObject target, float damage, bool isCrit, string damageType)
    {
        Attacker = attacker;
        Target = target;
        DamageAmount = damage;
        IsCrit = isCrit;
        DamageType = damageType;
    }
}
