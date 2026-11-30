using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Nuke", menuName = "Ability/Enemy/Nuke")]
[Tooltip("Deal damage to all heroes.")]
public class EA_Nuke : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        return owner.m_HeroManager.GetHeroParty().Cast<Actor>().ToList();
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        foreach (Actor H in owner.m_HeroManager.GetHeroParty())
            targets.Add(H);

        foreach (Actor target in targets)
        {
            Logging.Instance.Log($"Enemy {owner.name} uses Nuke {abilityName} on {target.name}", LoggingLevel.Verbose);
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
