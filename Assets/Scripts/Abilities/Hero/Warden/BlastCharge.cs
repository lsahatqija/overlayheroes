using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "BlastCharge", menuName = "Ability/Warden/BlastCharge")]
public class BlastCharge : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        var party = owner.m_EnemyManager.GetEnemyList();
        if (party.Count == 1)
            return new List<Actor> { party[0] };
        int first = Random.Range(1, party.Count);
        return new List<Actor> { party[first], party[first - 1] };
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
        if (owner.m_EnemyManager.GetEnemyList().Count > 0)
            return true;

        return false;
    }
}
}
