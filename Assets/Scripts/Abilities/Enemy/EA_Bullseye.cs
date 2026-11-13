using UnityEngine;

namespace OverlayHeroes.Runtime
{

using System.Collections.Generic;

[CreateAssetMenu(fileName = "Bullseye", menuName = "Ability/Enemy/Bullseye")]
[Tooltip("Deal damage to furthest hero.")]
public class EA_Bullseye : Ability
{
    public override void ApplyEffect()
    {
        if (owner.m_HeroManager.GetHeroParty().Count == 0)
            return;

        // find random target
        int r = owner.m_HeroManager.GetHeroParty().Count;
        Actor target = owner.m_HeroManager.GetHeroParty()[r - 1];

        if (target != null)
        {
            Logging.Instance.Log($"Enemy {owner.name} uses Bullsete {abilityName} on {target.name}", LoggingLevel.Verbose);
            float damage = BaseDamage;
            ActorStats ownerStats = currentStats;
            damage *= ownerStats.s_AttackDamage;

            DamageInfo damageInfo = new DamageInfo(owner, target, damage, ownerStats.s_CriticalChance, ownerStats.s_CriticalDamageMultiplier, damageType);
            EventBus.Publish(GameEvent.HeroDamaged, damageInfo);
        }
        List<Actor> targets = new List<Actor>();
        targets.Add(target);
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
