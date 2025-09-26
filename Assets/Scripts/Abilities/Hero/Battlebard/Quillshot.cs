using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Quillshot", menuName = "Ability/Bard/Quillshot")]
public class Quillshot : Ability
{
    public override void ApplyEffect()
    {
        Actor target = null;

        // target random enemy
        target = EnemyManager.Instance.GetEnemyAtPosition(Random.Range(0, EnemyManager.Instance.GetEnemyList().Count));

        if (target != null)
        {
            float damage = BaseDamage;
            damage *= currentStats.s_AttackDamage * (1f + scalingFactor * scalingValue);

            DamageInfo damageInfo = new DamageInfo(owner, target, damage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);

            float buildup = statusEffectBuildup;
            buildup *= currentStats.s_AttackDamage * (1f + scalingFactor * scalingValue);

            StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, target, statusEffectType, damage,
                statusEffectDuration * currentStats.s_BuffDuration, statusEffectTick / currentStats.s_AttackSpeed, buildup);
            EventBus.Publish(GameEvent.StatusEffectApplied, statusEffectInfo);

            List<Actor> actors = new List<Actor>();
            actors.Add(target);
            ApplyParticleEffect(actors);
        }
        else
            Logging.Instance.Log($"No valid target found by {owner.name} for Quillshot");
    }

    public override bool CheckCondition()
    {
        if (EnemyManager.Instance.GetEnemyList().Count >= 1)
            return true;

        return false;
    }
}
