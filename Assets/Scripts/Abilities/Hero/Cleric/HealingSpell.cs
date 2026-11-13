using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu (fileName = "Healing Spell", menuName = "Ability/Cleric/HealingSpell")]
public class HealingSpell : Ability
{
    public float BaseHealAmount = 10f;

    public override void ApplyEffect()
    {
        Actor target = owner;

        foreach (Hero hero in owner.m_HeroManager.GetHeroParty())
        {
            if (!hero.m_IsAlive) continue;
            // get lowest health hero
            if (hero.HealthPercentage() < target.HealthPercentage() && hero != owner)
                target = hero;
        }
        
        float healAmount = BaseHealAmount;
        healAmount *= currentStats.s_MiracleEfficiency * (1f + scalingFactor * scalingValue);

        HealInfo healInfo = new HealInfo(owner, target, healAmount, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier);
        EventBus.Publish(GameEvent.HeroHealed, healInfo);

        // also heal owner for half the amount
        HealInfo selfHealInfo = new HealInfo(owner, owner, healAmount * .5f, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier);
        EventBus.Publish(GameEvent.HeroHealed, selfHealInfo);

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
