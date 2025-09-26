using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "PickSwing", menuName = "Ability/Warden/PickSwing")]
public class PickSwing : Ability
{
    public override void ApplyEffect()
    {
        Actor target = null;

        // find nearest enemy
        target = EnemyManager.Instance.GetEnemyAtPosition(0);
        if (EnemyManager.Instance.GetEnemyAtPosition(1) != null && Random.Range(0f, 1f) < .3f)
            target = EnemyManager.Instance.GetEnemyAtPosition(1);

        if (target != null)
        {
            float damage = BaseDamage;
            damage *= currentStats.s_AttackDamage * (1f + scalingFactor * scalingValue);

            DamageInfo damageInfo = new DamageInfo(owner, target, damage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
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
