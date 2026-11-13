using UnityEngine;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "ScytheCleave", menuName = "Ability/Herald/ScytheCleave")]
public class ScytheCleave : Ability
{
    public override void ApplyEffect()
    {
        // target two closest enemies
        List<Actor> targets = new List<Actor>();
        targets.Add(owner.m_EnemyManager.GetEnemyList()[0]);
        if (owner.m_EnemyManager.GetEnemyList().Count > 1)
            targets.Add(owner.m_EnemyManager.GetEnemyList()[1]);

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
