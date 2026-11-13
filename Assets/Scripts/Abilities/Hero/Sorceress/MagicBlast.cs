using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Magic Blast", menuName = "Ability/Sorceress/Magic Blast")]
public class MagicBlast : Ability
{
    public override void ApplyEffect()
    {
        // target two random enemies. if only 2 enemies, target 1 and double the damage
        List<Actor> targets = new List<Actor>();

        if (owner.m_EnemyManager.GetEnemyList().Count > 2)
        {
            targets.Add(owner.m_EnemyManager.GetEnemyAtPosition(Random.Range(0, 2)));
            targets.Add(owner.m_EnemyManager.GetEnemyAtPosition(Random.Range(2, owner.m_EnemyManager.GetEnemyList().Count)));
        }
        else
        {
            targets.Add(owner.m_EnemyManager.GetEnemyAtPosition(Random.Range(0, owner.m_EnemyManager.GetEnemyList().Count)));
            scaledDamage *= 2f;
        }

        foreach (Actor enemy in targets)
        {
            DamageInfo damageInfo = new DamageInfo(owner, enemy, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);
        }

        ApplyParticleEffect(targets);
    }

    public override bool CheckCondition()
    {
        if (owner.m_EnemyManager.GetEnemyList().Count >= 1)
            return true;

        return false;
    }

}
}
