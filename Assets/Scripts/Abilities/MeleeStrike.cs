using UnityEngine;

[CreateAssetMenu(fileName = "Melee Strike", menuName = "Ability/Melee Strike")]
public class MeleeStrike : Ability
{
    public float BaseDamage = 10f;

    public override void ApplyEffect()
    {
        Actor target = null;

        // find nearest enemy
        target = EnemyManager.Instance.GetEnemyList()[0];

        if (target != null)
        {
            float damage = BaseDamage;
            ActorStats ownerStats = owner.GetCurrentStats();
            damage *= ownerStats.s_AttackDamage;
            target.TakeDamage(new DamageInfo(owner, target, damage, ownerStats.s_CriticalChance, ownerStats.s_CriticalDamageMultiplier, ownerStats.s_ArmorPenetration, damageType));
        }
    }

    public override bool CheckCondition()
    {
        if (EnemyManager.Instance.GetEnemyList().Count > 0)
            return true;

        return false;
    }
}
