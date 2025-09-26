using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SoulClaim", menuName = "Ability/Herald/SoulClaim")]
public class SoulClaim : Ability
{
    public override void ApplyEffect()
    {
        Actor target = null;
        float damage = BaseDamage;
        float buildup = statusEffectBuildup;
        buildup *= currentStats.s_MagicEfficiency * (1f + scalingFactor * scalingValue);
        // target one random enemy
        target = EnemyManager.Instance.GetEnemyAtPosition(Random.Range(0, EnemyManager.Instance.GetEnemyList().Count));

        if (target != null)
        {
            DamageInfo damageInfo = new DamageInfo(owner, target, damage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);

            StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, target, statusEffectType, damage,
                statusEffectDuration * currentStats.s_BuffDuration, statusEffectTick / currentStats.s_AttackSpeed, buildup);
            EventBus.Publish(GameEvent.StatusEffectApplied, statusEffectInfo);

            // also heal owner for half the amount
            HealInfo selfHealInfo = new HealInfo(owner, owner, damage * .5f, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier);
            EventBus.Publish(GameEvent.HeroHealed, selfHealInfo);
        }

        List<Actor> actors = new List<Actor>();
        actors.Add(target);
        if (target != owner)
            actors.Add(owner);
        ApplyParticleEffect(actors);
    }

    public override bool CheckCondition()
    {
        if (EnemyManager.Instance.GetEnemyList().Count >= 1)
            return true;

        return false;
    }
}
