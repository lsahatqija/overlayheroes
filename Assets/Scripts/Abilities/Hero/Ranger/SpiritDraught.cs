using UnityEngine;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "SpiritDraught", menuName = "Ability/Ranger/SpiritDraught")]
public class SpiritDraught : Ability
{
    public float BaseHealAmount = 10f;

    protected override List<Actor> SelectCastTargets()
    {
        Actor target = owner;
        foreach (Hero hero in owner.m_HeroManager.GetHeroParty())
            if (IsValidTarget(hero) && hero.HealthPercentage() < target.HealthPercentage())
                target = hero;
        return new List<Actor> { target };
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        Actor target = targets[0];
        float healAmount = BaseHealAmount;
        healAmount *= PowerMultiplier() * (1f + scalingFactor * scalingValue);

        HealInfo healInfo = new HealInfo(owner, target, healAmount, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier);
        CombatEvents.ApplyHealing(healInfo);

        List<Actor> actors = new List<Actor>();
        actors.Add(target);
        if (target != owner)
            actors.Add(owner);
        ApplyParticleEffect(actors, 0f);
    }

    public override bool CheckCondition()
    {
        foreach (Hero hero in owner.m_HeroManager.GetHeroParty())
        {
            if (hero.HealthPercentage() < .8f)
                return true;
        }

        return false;
    }
}
}
