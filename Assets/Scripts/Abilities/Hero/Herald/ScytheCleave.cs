using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "ScytheCleave", menuName = "Ability/Herald/ScytheCleave")]
public class ScytheCleave : Ability
{
    public override void ApplyEffect()
    {
        float damage = BaseDamage;
        float buildup = statusEffectBuildup;
        buildup *= currentStats.s_AttackDamage * (1f + scalingFactor * scalingValue);
        // target two closest enemies
        List<Actor> targets = new List<Actor>();
        targets.Add(EnemyManager.Instance.GetEnemyList()[0]);
        if (EnemyManager.Instance.GetEnemyList().Count > 1)
            targets.Add(EnemyManager.Instance.GetEnemyList()[1]);

        foreach (Actor enemy in targets)
        {
            DamageInfo damageInfo = new DamageInfo(owner, enemy, damage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);

            StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, enemy, statusEffectType, damage,
                statusEffectDuration * currentStats.s_BuffDuration, statusEffectTick / currentStats.s_AttackSpeed, buildup);
            EventBus.Publish(GameEvent.StatusEffectApplied, statusEffectInfo);
        }
        ApplyParticleEffect(targets);
    }

    public override bool CheckCondition()
    {
        if (EnemyManager.Instance.GetEnemyList().Count >= 1)
            return true;

        return false;
    }
}
