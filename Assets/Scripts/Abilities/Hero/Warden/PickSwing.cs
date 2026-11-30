using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "PickSwing", menuName = "Ability/Warden/PickSwing")]
public class PickSwing : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        var party = owner.m_EnemyManager.GetEnemyList();
        int index = party.Count > 1 && Random.value < .3f ? 1 : 0;
        return new List<Actor> { party[index] };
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
