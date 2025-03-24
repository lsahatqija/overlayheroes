using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu (fileName = "Healing Spell", menuName = "Ability/HealingSpell")]
public class HealingSpell : Ability
{
    public float BaseHealAmount = 10f;

    public override void ApplyEffect()
    {
        Actor target = owner;

        foreach (Hero hero in HeroManager.Instance.GetHeroParty())
        {
            // get lowest health hero
            if (hero.HealthPercentage() < target.HealthPercentage() && hero != owner)
                target = hero;
        }
        
        float healAmount = BaseHealAmount;
        healAmount *= owner.GetCurrentStats().s_MagicEfficiency * (1f + scalingFactor * scalingValue);

        HealInfo healInfo = new HealInfo(owner, target, healAmount, owner.GetCurrentStats().s_CriticalChance, owner.GetCurrentStats().s_CriticalDamageMultiplier);
        EventBus.Publish(GameEvent.HeroHealed, healInfo);

        // also heal owner for half the amount
        HealInfo selfHealInfo = new HealInfo(owner, owner, healAmount * .5f, owner.GetCurrentStats().s_CriticalChance, owner.GetCurrentStats().s_CriticalDamageMultiplier);
        EventBus.Publish(GameEvent.HeroHealed, selfHealInfo);
    }

    public override bool CheckCondition()
    {
        foreach (Hero hero in HeroManager.Instance.GetHeroParty())
        {
            if (hero.HealthPercentage() < 1f)
                return true;
        }

        return false;
    }
}
