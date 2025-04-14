using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Melee Swipe", menuName = "Ability/Enemy/Melee Swipe")]
public class EnemyMeleeSwipe : Ability
{
    public float BaseDamage = 10f;

    public override void ApplyEffect()
    {
        Actor target = null;

        // find nearest enemy
        if (HeroManager.Instance.GetHeroParty().Count == 0)
            return;

        target = HeroManager.Instance.GetHeroParty()[0];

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