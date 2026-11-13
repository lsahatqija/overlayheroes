using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "PickSwing", menuName = "Ability/Warden/PickSwing")]
public class PickSwing : Ability
{
    public override void ApplyEffect()
    {
        Actor target = null;

        // find nearest enemy
        target = owner.m_EnemyManager.GetEnemyAtPosition(0);
        if (owner.m_EnemyManager.GetEnemyAtPosition(1) != null && Random.Range(0f, 1f) < .3f)
            target = owner.m_EnemyManager.GetEnemyAtPosition(1);

        if (target != null)
        {
            DamageInfo damageInfo = new DamageInfo(owner, target, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);

            List<Actor> actors = new List<Actor>();
            actors.Add(target);
            ApplyParticleEffect(actors);
        }
        else
            Logging.Instance.Log($"No valid target found by {owner.name} for Melee Strike", LoggingLevel.Verbose);
    }

    public override bool CheckCondition()
    {
        if (owner.m_EnemyManager.GetEnemyList().Count > 0)
            return true;

        return false;
    }
}
}
