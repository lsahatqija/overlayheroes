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
        healAmount *= owner.GetCurrentStats().s_MagicEfficiency;
        target.Heal(healAmount);

        // also heal owner for half the amount
        owner.Heal(healAmount * .5f);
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
