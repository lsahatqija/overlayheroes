using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Assassinate", menuName = "Ability/Enemy/Assassinate")]
[Tooltip("Assassinate the enemy with the lowest health percentage.")]
public class EA_Assassinate : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        var party = owner.m_HeroManager.GetHeroParty();
        Actor target = party[Random.Range(0, party.Count)];
        foreach (Hero hero in party)
            if (hero.HealthPercentage() < target.HealthPercentage())
                target = hero;
        return new List<Actor> { target };
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        Actor target = targets[0];
        CombatEvents.ApplyDamage(new DamageInfo(owner, target, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType));
        ApplyParticleEffect(targets);
    }

    public override bool CheckCondition()
    {
        if (owner.m_HeroManager.GetHeroParty().Count > 0)
            return true;

        return false;
    }
}
}
