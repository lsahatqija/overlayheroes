using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "AriaOfValor", menuName = "Ability/Bard/AriaOfValor")]
public class AriaOfValor : Ability
{
    public float BaseHealAmount = 10f;

    protected override List<Actor> SelectCastTargets()
    {
        return owner.m_HeroManager.GetHeroParty().Cast<Actor>().ToList();
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        float healAmount = BaseHealAmount;
        healAmount *= PowerMultiplier() * (1f + scalingFactor * scalingValue);

        foreach (Actor target in targets)
        {
            HealInfo healInfo = new HealInfo(owner, target, healAmount, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier);
            CombatEvents.ApplyHealing(healInfo);
        }

        ApplyParticleEffect(targets, 0f);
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
