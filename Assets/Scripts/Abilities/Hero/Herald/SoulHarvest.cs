using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "SoulHarvest", menuName = "Ability/Herald/SoulHarvest")]
public class SoulHarvest : Ability
{
    public override void ApplyEffect()
    {
        List<Actor> actors = new List<Actor>();
        // target all enemies
        foreach (Enemy enemy in owner.m_EnemyManager.GetEnemyList())
            actors.Add(enemy);

        foreach (Actor target in actors)
        {
            DamageInfo damageInfo = new DamageInfo(owner, target, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);

            StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, target, statusEffectType, scaledStatusDamage,
                statusEffectDuration, statusEffectTick / currentStats.s_AttackSpeed, scaledBuildup);
            EventBus.Publish(GameEvent.StatusEffectApplied, statusEffectInfo);
        }

        // also buff an ally
        ApplyParticleEffect(actors);
    }

    public override bool CheckCondition()
    {
        if (owner.m_EnemyManager.GetEnemyList().Count >= 2)
            return true;

        return false;
    }
}
}
