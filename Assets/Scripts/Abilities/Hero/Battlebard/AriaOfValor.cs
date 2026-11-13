using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "AriaOfValor", menuName = "Ability/Bard/AriaOfValor")]
public class AriaOfValor : Ability
{
    public float BaseHealAmount = 10f;

    public override void ApplyEffect()
    {
        List<Actor> actors = new List<Actor>();

        float healAmount = BaseHealAmount;
        healAmount *= currentStats.s_MiracleEfficiency * (1f + scalingFactor * scalingValue);

        foreach (Hero hero in owner.m_HeroManager.GetHeroParty())
        {
            if (!hero.m_IsAlive) continue;
            actors.Add(hero);
        }

        foreach (Actor target in actors)
        {
            HealInfo healInfo = new HealInfo(owner, target, healAmount, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier);
            EventBus.Publish(GameEvent.HeroHealed, healInfo);
        }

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
