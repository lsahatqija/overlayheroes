using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SoulHarvest", menuName = "Ability/Herald/SoulHarvest")]
public class SoulHarvest : Ability
{
    public override void ApplyEffect()
    {
        List<Actor> actors = new List<Actor>();
        float damage = BaseDamage;
        float buildup = statusEffectBuildup;
        buildup *= currentStats.s_MagicEfficiency * (1f + scalingFactor * scalingValue);
        // target all enemies
        foreach (Enemy enemy in EnemyManager.Instance.GetEnemyList())
            actors.Add(enemy);

        foreach (Actor target in actors)
        {
            DamageInfo damageInfo = new DamageInfo(owner, target, damage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);

            StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, target, statusEffectType, damage,
                statusEffectDuration * currentStats.s_BuffDuration, statusEffectTick / currentStats.s_AttackSpeed, buildup);
            EventBus.Publish(GameEvent.StatusEffectApplied, statusEffectInfo);
        }

        // also buff an ally

        ApplyParticleEffect(actors);
    }

    public override bool CheckCondition()
    {
        if (EnemyManager.Instance.GetEnemyList().Count >= 2)
            return true;

        return false;
    }
}
