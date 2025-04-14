using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EnemyCleave", menuName = "Ability/Enemy/Enemy Cleave")]
public class EnemyCleave : Ability
{
    public float BaseDamage = 10f;
    public override void ApplyEffect()
    {
        // find nearest enemy
        if (HeroManager.Instance.GetHeroParty().Count == 0)
            return;

        foreach (Actor target in HeroManager.Instance.GetHeroParty())
        {
            float damage = BaseDamage;
            ActorStats ownerStats = currentStats;
            damage *= ownerStats.s_AttackDamage;

            DamageInfo damageInfo = new DamageInfo(owner, target, damage, ownerStats.s_CriticalChance, ownerStats.s_CriticalDamageMultiplier, ownerStats.s_ArmorPenetration, damageType);
            EventBus.Publish(GameEvent.HeroDamaged, damageInfo);
        }
    }

    public override bool CheckCondition()
    {
        if (EnemyManager.Instance.GetEnemyList().Count > 0)
            return true;

        return false;
    }
}
