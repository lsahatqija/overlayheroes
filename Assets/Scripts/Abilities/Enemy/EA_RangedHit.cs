using UnityEngine;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Ranged Hit", menuName = "Ability/Enemy/Ranged Hit")]
[Tooltip("Deal damage to random hero.")]
public class EA_RangedHit : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        return new List<Actor> { owner.m_HeroManager.GetHeroParty()[Random.Range(0, owner.m_HeroManager.GetHeroParty().Count)] };
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        Actor target = targets[0];
        Logging.Instance.Log($"Enemy {owner.name} uses Ranged Hit {abilityName} on {target.name}", LoggingLevel.Verbose);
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
