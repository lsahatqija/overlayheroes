using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "SoulHarvest", menuName = "Ability/Herald/SoulHarvest")]
public class SoulHarvest : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        return owner.m_EnemyManager.GetEnemyList().Cast<Actor>().ToList();
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        foreach (Actor target in targets)
        {
            DamageInfo damageInfo = new DamageInfo(owner, target, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            CombatEvents.ApplyDamage(damageInfo);

            StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, target, statusEffectType, scaledStatusDamage,
                statusEffectDuration, statusEffectTick, scaledBuildup);
            CombatEvents.ApplyStatus(statusEffectInfo);
        }

        // also buff an ally
        ApplyParticleEffect(targets);
    }

    public override bool CheckCondition()
    {
        if (owner.m_EnemyManager.GetEnemyList().Count >= 2)
            return true;

        return false;
    }
}
}
