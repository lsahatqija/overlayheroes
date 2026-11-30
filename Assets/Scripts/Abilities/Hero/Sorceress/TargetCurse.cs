using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Target Curse", menuName = "Ability/Sorceress/Curse Target")]
public class TargetCurse : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        return new List<Actor> { owner.m_EnemyManager.GetEnemyList()[Random.Range(0, owner.m_EnemyManager.GetEnemyList().Count)] };
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        Actor target = targets[0];
        StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, target, statusEffectType, scaledDamage, 
            statusEffectDuration, statusEffectTick, scaledBuildup);
        CombatEvents.ApplyStatus(statusEffectInfo);

        List<Actor> actors = new List<Actor>();
        actors.Add(target);

        ApplyParticleEffect(actors);
    }

    public override bool CheckCondition()
    {
        if (owner.m_EnemyManager.GetEnemyList().Count >= 1)
            return true;

        return false;
    }
}
}
