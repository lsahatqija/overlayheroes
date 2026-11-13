using UnityEngine;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "SpiritDraught", menuName = "Ability/Ranger/SpiritDraught")]
public class SpiritDraught : Ability
{
    public float BaseHealAmount = 10f;

    public override void ApplyEffect()
    {
        Actor target = owner;

        foreach (Hero hero in owner.m_HeroManager.GetHeroParty())
        {
            if (!hero.m_IsAlive) continue;
            // get lowest health hero including self
            if (hero.HealthPercentage() < target.HealthPercentage())
                target = hero;
        }

        float healAmount = BaseHealAmount;
        healAmount *= currentStats.s_MiracleEfficiency * (1f + scalingFactor * scalingValue);

        HealInfo healInfo = new HealInfo(owner, target, healAmount, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier);
        EventBus.Publish(GameEvent.HeroHealed, healInfo);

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
