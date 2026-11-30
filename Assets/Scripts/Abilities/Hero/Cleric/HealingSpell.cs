using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu (fileName = "Healing Spell", menuName = "Ability/Cleric/HealingSpell")]
public class HealingSpell : Ability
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

        // also heal owner for half the amount
        HealInfo selfHealInfo = new HealInfo(owner, owner, healAmount * .5f, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier);
        CombatEvents.ApplyHealing(selfHealInfo);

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
            if (hero.HealthPercentage() < .9f)
                return true;
        }

        return false;
    }
}
}
