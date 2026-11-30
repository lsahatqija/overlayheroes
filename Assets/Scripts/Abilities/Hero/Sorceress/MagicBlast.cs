using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Magic Blast", menuName = "Ability/Sorceress/Magic Blast")]
public class MagicBlast : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        var party = owner.m_EnemyManager.GetEnemyList();
        return party.Count > 2
            ? new List<Actor> { party[Random.Range(0, 2)], party[Random.Range(2, party.Count)] }
            : new List<Actor> { party[Random.Range(0, party.Count)] };
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        if (lockedTargets.Count == 1)
            scaledDamage *= 2f;

        foreach (Actor enemy in targets)
        {
            DamageInfo damageInfo = new DamageInfo(owner, enemy, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            CombatEvents.ApplyDamage(damageInfo);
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
