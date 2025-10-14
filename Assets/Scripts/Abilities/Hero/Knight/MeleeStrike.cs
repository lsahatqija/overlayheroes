using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Melee Strike", menuName = "Ability/Knight/Melee Strike")]
public class MeleeStrike : Ability
{
    public override void ApplyEffect()
    {
        Actor target = null;

        // find nearest enemy
        target = EnemyManager.Instance.GetEnemyAtPosition(0);

        if (target != null)
        {
            DamageInfo damageInfo = new DamageInfo(owner, target, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);

            List<Actor> actors = new List<Actor>();
            actors.Add(target);
            ApplyParticleEffect(actors);
        }
        else
            Logging.Instance.Log($"No valid target found by {owner.name} for Melee Strike");
    }

    public override bool CheckCondition()
    {
        if (EnemyManager.Instance.GetEnemyList().Count > 0)
            return true;

        return false;
    }
}