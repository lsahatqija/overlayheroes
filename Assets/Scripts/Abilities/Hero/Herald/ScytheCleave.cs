using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "ScytheCleave", menuName = "Ability/Herald/ScytheCleave")]
public class ScytheCleave : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        return owner.m_EnemyManager.GetEnemyList().Take(2).Cast<Actor>().ToList();
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        foreach (Actor enemy in targets)
        {
            DamageInfo damageInfo = new DamageInfo(owner, enemy, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            CombatEvents.ApplyDamage(damageInfo);

            StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, enemy, statusEffectType, scaledStatusDamage,
                statusEffectDuration, statusEffectTick, scaledBuildup);
            CombatEvents.ApplyStatus(statusEffectInfo);
        }
        ApplyParticleEffect(targets);
    }

    public override bool CheckCondition()
    {
        if (owner.m_EnemyManager.GetEnemyList().Count >= 1)
            return true;

        return false;
    }
}
}
