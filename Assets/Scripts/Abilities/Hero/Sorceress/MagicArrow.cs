using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

[CreateAssetMenu(fileName = "Magic Arrow", menuName = "Ability/Sorceress/Magic Arrow")]
public class MagicArrow : Ability
{
    public float BaseDamage = 10f;
    int targetIndex = -1;

    public override void ApplyEffect()
    {
        Enemy target = EnemyManager.Instance.GetEnemyAtPosition(targetIndex) as Enemy;
        if (target == null)
            return;

        float damage = BaseDamage;
        if (target.HealthPercentage() < .25f)
            damage *= 2f;

        damage *= currentStats.s_AttackDamage * (1f + scalingFactor * scalingValue);

        DamageInfo damageInfo = new DamageInfo(owner, target, damage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, currentStats.s_ArmorPenetration, damageType);
        EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);

        List<Actor> actors = new List<Actor>();
        actors.Add(target);

        // but also pierce the target and hit the enemy right behind them
        if (targetIndex >= EnemyManager.Instance.GetEnemyList().Count)
            return;
        Enemy target2 = EnemyManager.Instance.GetEnemyAtPosition(targetIndex + 1) as Enemy;
        if (target2 != null)
        {
            DamageInfo damageInfo2 = new DamageInfo(owner, target2, damage / 2f, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, currentStats.s_ArmorPenetration, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo2);
            actors.Add(target2);
        }

        ApplyParticleEffect(actors);
    }

    public override bool CheckCondition()
    {
        if (EnemyManager.Instance.GetEnemyList().Count < 1)
            return false;

        for (int i = 0; i < EnemyManager.Instance.GetEnemyList().Count - 1; i++)
        {
            Enemy enemy = EnemyManager.Instance.GetEnemyAtPosition(i) as Enemy;
            // get lowest health hero
            if (enemy.HealthPercentage() < .6f)
            {
                targetIndex = i;
                return true;
            }
        }

        return false;
    }
}
