using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "ArrowVolley", menuName = "Ability/Ranger/ArrowVolley")]
public class ArrowVolley : Ability
{
    public override void ApplyEffect()
    {

        // target two random enemies. if only 2 enemies, target 1 and double the damage
        List<Actor> targets = new List<Actor>();
        targets.Add(owner.m_EnemyManager.GetEnemyAtPosition(0));
        if (owner.m_EnemyManager.GetEnemyAtPosition(1) != null) targets.Add(owner.m_EnemyManager.GetEnemyAtPosition(1));
        if (owner.m_EnemyManager.GetEnemyAtPosition(2) != null) targets.Add(owner.m_EnemyManager.GetEnemyAtPosition(2));

        foreach (Actor enemy in targets)
        {
            DamageInfo damageInfo = new DamageInfo(owner, enemy, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);

            StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, enemy, statusEffectType, scaledStatusDamage,
                statusEffectDuration, statusEffectTick / currentStats.s_AttackSpeed, scaledBuildup);
            EventBus.Publish(GameEvent.StatusEffectApplied, statusEffectInfo);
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
