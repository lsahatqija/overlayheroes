using OverlayHeroes.Combat;

namespace OverlayHeroes.Runtime
{

public class DamageObject
{
    public Actor Attacker; // Hero or Enemy dealing damage
    public Actor Target;   // Hero or Enemy receiving damage
    public float DamageAmount;
    public bool Crit; // Indicates if the damage was a critical hit
    public DamageOutcome Outcome { get; }
    public DamageType DamageType; // Physical, Fire, Poison, etc.

    public DamageObject(Actor attacker, Actor target, float damage, bool crit, DamageOutcome outcome, DamageType damageType)
    {
        Attacker = attacker;
        Target = target;
        DamageAmount = damage;
        Crit = crit;
        Outcome = outcome;
        DamageType = damageType;
    }
}
}
