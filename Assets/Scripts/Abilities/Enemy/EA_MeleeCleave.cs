using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Melee Cleave", menuName = "Ability/Enemy/Melee Cleave")]
[Tooltip("Deal damage to two closest heroes.")]
public class EA_MeleeCleave : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        return owner.m_HeroManager.GetHeroParty().Take(2).Cast<Actor>().ToList();
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        foreach (Actor target in targets)
        {
            Logging.Instance.Log($"Enemy {owner.name} uses Melee Cleave {abilityName} on {target.name}", LoggingLevel.Verbose);
            DamageInfo damageInfo = new DamageInfo(owner, target, scaledDamage,
                currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            CombatEvents.ApplyDamage(damageInfo);
        }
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
