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
        
        if (target.HealthPercentage() < .25f)
            scaledDamage *= 3f;

        DamageInfo damageInfo = new DamageInfo(owner, target, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
        EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);

        StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, target, statusEffectType, scaledStatusDamage,
            statusEffectDuration, statusEffectTick / currentStats.s_AttackSpeed, scaledBuildup);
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
