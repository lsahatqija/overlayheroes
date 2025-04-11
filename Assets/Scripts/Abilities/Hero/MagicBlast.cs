using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Magic Blast", menuName = "Ability/Sorceress/Magic Blast")]
public class MagicBlast : Ability
{
    public float BaseDamage = 10f;

    public override void ApplyEffect()
    {
        float damage = BaseDamage;

        // target two middle enemies. if only one middle enemy, double damage
        List<Actor> targets = new List<Actor>();
        if (EnemyManager.Instance.GetEnemyList().Count == 4)
        {
            targets.Add(EnemyManager.Instance.GetEnemyAtPosition(1));
            targets.Add(EnemyManager.Instance.GetEnemyAtPosition(2));
        }
        else if (EnemyManager.Instance.GetEnemyList().Count == 3)
        {
            targets.Add(EnemyManager.Instance.GetEnemyAtPosition(1));
            damage *= 2f;
        }
        damage *= currentStats.s_AttackDamage * (1f + scalingFactor * scalingValue);

        foreach (Actor enemy in targets)
        {
            DamageInfo damageInfo = new DamageInfo(owner, enemy, damage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, currentStats.s_ArmorPenetration, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);
        }
    }

    public override bool CheckCondition()
    {
        if (EnemyManager.Instance.GetEnemyList().Count >= 3)
            return true;

        return false;
    }

}
