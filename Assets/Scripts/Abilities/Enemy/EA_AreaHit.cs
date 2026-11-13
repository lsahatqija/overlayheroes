using UnityEngine;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Area Hit", menuName = "Ability/Enemy/Area Hit")]
[Tooltip("Hits 2 adjacent random targets in the hero party")]
public class EA_AreaHit : Ability
{
    public override void ApplyEffect()
    {
        if (owner.m_HeroManager.GetHeroParty().Count == 0)
            return;

        // find random target
        int r = Random.Range(0, owner.m_HeroManager.GetHeroParty().Count - 1);
        List<Actor> targets = new List<Actor>();
        targets.Add(owner.m_HeroManager.GetHeroParty()[r]);
        if (owner.m_HeroManager.GetHeroParty().Count > 1 && owner.m_HeroManager.GetHeroParty()[r + 1] != null)
            targets.Add(owner.m_HeroManager.GetHeroParty()[r + 1]);

        foreach (Actor target in targets)
        {
            Logging.Instance.Log($"Enemy {owner.name} uses Area Hit {abilityName} on {target.name}", LoggingLevel.Verbose);
            float damage = BaseDamage;
            ActorStats ownerStats = currentStats;
            damage *= ownerStats.s_AttackDamage;

            DamageInfo damageInfo = new DamageInfo(owner, target, damage, ownerStats.s_CriticalChance, ownerStats.s_CriticalDamageMultiplier, damageType);
            EventBus.Publish(GameEvent.HeroDamaged, damageInfo);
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
