using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

[CreateAssetMenu(fileName = "Back Stab", menuName = "Ability/Rogue/Back Stab")]
public class BackStab : Ability
{
    Actor target = null;

    public override void ApplyEffect()
    {
        if (target == null)
            return;
        
        float damage = BaseDamage;
        if (target.HealthPercentage() < .25f)
            damage *= 3f;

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

    public override bool CheckCondition()
    {
        foreach (Enemy enemy in EnemyManager.Instance.GetEnemyList())
        {
            // get lowest health hero
            if (enemy.HealthPercentage() < .5f)
            {
                target = enemy;
                return true;
            }
        }

        return false;
    }
}
