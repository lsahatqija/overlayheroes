using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Melee Strike", menuName = "Ability/Knight/Melee Strike")]
public class MeleeStrike : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        return new List<Actor> { owner.m_EnemyManager.GetEnemyList()[0] };
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        Actor target = targets[0];
        DamageInfo damageInfo = new DamageInfo(owner, target, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
        CombatEvents.ApplyDamage(damageInfo);

        List<Actor> actors = new List<Actor>();
        actors.Add(target);
        ApplyParticleEffect(actors);
    }

    public override bool CheckCondition()
    {
        if (owner.m_EnemyManager.GetEnemyList().Count > 0)
            return true;

        return false;
    }
}
}
