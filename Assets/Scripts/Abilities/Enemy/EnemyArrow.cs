using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Enemy Arrow", menuName = "Ability/Enemy/Enemy Arrow")]
public class EnemyArrow : Ability
{
    public float BaseDamage = 10f;

    public override void ApplyEffect()
    {
        int r = Random.Range(0, HeroManager.Instance.GetHeroParty().Count);
        Actor target = HeroManager.Instance.GetHeroParty()[r];

        // find nearest enemy
        if (HeroManager.Instance.GetHeroParty().Count == 0)
            return;

        foreach(Hero H in HeroManager.Instance.GetHeroParty())
        {
            if (H.HealthPercentage() < target.HealthPercentage())
                target = H;
        }

        if (target != null)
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
