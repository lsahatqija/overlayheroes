using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Heartpiercer", menuName = "Ability/Ranger/Heartpiercer")]
public class Heartpiercer : Ability
{
    public override void ApplyEffect()
    {
        Actor target = null;

        // find furthest enemy
        target = EnemyManager.Instance.GetEnemyAtPosition(EnemyManager.Instance.GetEnemyList().Count - 1);
        // randomize the target half the time
        if (Random.Range(0f, 1f) < 0.5f)
            target = EnemyManager.Instance.GetEnemyAtPosition(Random.Range(0, EnemyManager.Instance.GetEnemyList().Count));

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
            Logging.Instance.Log($"No valid target found by {owner.name} for Melee Strike");
    }

    public override bool CheckCondition()
    {
        if (EnemyManager.Instance.GetEnemyList().Count > 0)
            return true;

        return false;
    }
}
