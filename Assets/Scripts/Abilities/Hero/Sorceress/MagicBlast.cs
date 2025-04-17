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

        // target two random enemies. if only 2 enemies, target 1 and double the damage
        List<Actor> targets = new List<Actor>();

        if (EnemyManager.Instance.GetEnemyList().Count > 2)
        {
            targets.Add(EnemyManager.Instance.GetEnemyAtPosition(Random.Range(0, 2)));
            targets.Add(EnemyManager.Instance.GetEnemyAtPosition(Random.Range(2, EnemyManager.Instance.GetEnemyList().Count)));
        }
        else
        {
            targets.Add(EnemyManager.Instance.GetEnemyAtPosition(Random.Range(0, EnemyManager.Instance.GetEnemyList().Count)));
            damage *= 2f;
        }
        damage *= currentStats.s_AttackDamage * (1f + scalingFactor * scalingValue);

        foreach (Actor enemy in targets)
        {
            DamageInfo damageInfo = new DamageInfo(owner, enemy, damage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, currentStats.s_ArmorPenetration, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);
        }

        ApplyParticleEffect(targets);
    }

    public override bool CheckCondition()
    {
        if (EnemyManager.Instance.GetEnemyList().Count >= 1)
            return true;

        return false;
    }

}
