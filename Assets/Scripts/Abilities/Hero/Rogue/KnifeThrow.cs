using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Knife Throw", menuName = "Ability/Rogue/Knife Throw")]
public class KnifeThrow : Ability
{
    public override void ApplyEffect()
    {
        Actor target = null;

        // find furthest enemy
        target = owner.m_EnemyManager.GetEnemyAtPosition(owner.m_EnemyManager.GetEnemyList().Count - 1);
        // randomize the target half the time
        if (Random.Range(0f, 1f) < 0.5f)
            target = owner.m_EnemyManager.GetEnemyAtPosition(Random.Range(0, owner.m_EnemyManager.GetEnemyList().Count));

        if (target != null)
        {
            DamageInfo damageInfo = new DamageInfo(owner, target, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);

            StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, target, statusEffectType, scaledStatusDamage,
                statusEffectDuration, statusEffectTick / currentStats.s_AttackSpeed, scaledBuildup);
            EventBus.Publish(GameEvent.StatusEffectApplied, statusEffectInfo);

            List<Actor> actors = new List<Actor>();
            actors.Add(target);
            ApplyParticleEffect(actors);
        }
        else
            Logging.Instance.Log($"No valid target found by {owner.name} for Knife Throw", LoggingLevel.Verbose);
    }

    public override bool CheckCondition()
    {
        if (owner.m_EnemyManager.GetEnemyList().Count > 1)
            return true;

        return false;
    }
}
}
