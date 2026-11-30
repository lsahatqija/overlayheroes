using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Area Hit", menuName = "Ability/Enemy/Area Hit")]
[Tooltip("Hits 2 adjacent random targets in the hero party")]
public class EA_AreaHit : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        var party = owner.m_HeroManager.GetHeroParty();
        int first = Random.Range(0, party.Count - 1);
        return party.Skip(first).Take(2).Cast<Actor>().ToList();
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        foreach (Actor target in targets)
        {
            Logging.Instance.Log($"Enemy {owner.name} uses Area Hit {abilityName} on {target.name}", LoggingLevel.Verbose);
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
