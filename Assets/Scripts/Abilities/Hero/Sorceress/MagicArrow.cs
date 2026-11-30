using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Magic Arrow", menuName = "Ability/Sorceress/Magic Arrow")]
public class MagicArrow : Ability
{
    public override bool CheckCondition() => true;

    protected override List<Actor> SelectCastTargets()
    {
        var party = owner.m_EnemyManager.GetEnemyList();
        for (int i = 0; i < party.Count - 1; i++)
            if (IsValidTarget(party[i]) && party[i].HealthPercentage() < .6f)
                return new List<Actor> { party[i], party[i + 1] };
        return new List<Actor>();
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        Actor primary = lockedTargets[0];
        float damage = scaledDamage * (targets.Contains(primary) && primary.HealthPercentage() < .25f ? 2f : 1f);
        foreach (Actor target in targets)
            CombatEvents.ApplyDamage(new DamageInfo(owner, target, target == primary ? damage : damage / 2f,
                currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType));
        ApplyParticleEffect(targets);
    }
}
}
