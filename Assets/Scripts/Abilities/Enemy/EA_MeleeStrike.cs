using UnityEngine;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Melee Strike", menuName = "Ability/Enemy/Melee Strike")]
[Tooltip("Deal damage to closest hero.")]
public class EA_MeleeStrike : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        return new List<Actor> { owner.m_HeroManager.GetHeroParty()[0] };
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        Actor target = targets[0];
        Logging.Instance.Log($"Enemy {owner.name} uses Melee Strike {abilityName} on {target.name}", LoggingLevel.Verbose);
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
