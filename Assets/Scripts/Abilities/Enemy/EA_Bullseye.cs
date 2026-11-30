using UnityEngine;

namespace OverlayHeroes.Runtime
{

using System.Collections.Generic;

[CreateAssetMenu(fileName = "Bullseye", menuName = "Ability/Enemy/Bullseye")]
[Tooltip("Deal damage to furthest hero.")]
public class EA_Bullseye : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        return new List<Actor> { owner.m_HeroManager.GetHeroParty()[owner.m_HeroManager.GetHeroParty().Count - 1] };
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        Actor target = targets[0];
        Logging.Instance.Log($"Enemy {owner.name} uses Bullsete {abilityName} on {target.name}", LoggingLevel.Verbose);
        DamageInfo damageInfo = new DamageInfo(owner, target, scaledDamage,
            currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
        CombatEvents.ApplyDamage(damageInfo);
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
