using UnityEngine;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Melee Strike", menuName = "Ability/Enemy/Melee Strike")]
[Tooltip("Deal damage to closest hero.")]
public class EA_MeleeStrike : Ability
{
    public override void ApplyEffect()
    {
        Actor target = null;

        // find nearest enemy
        if (owner.m_HeroManager.GetHeroParty().Count == 0)
            return;

        target = owner.m_HeroManager.GetHeroParty()[0];

        if (target != null)
        {
            Logging.Instance.Log($"Enemy {owner.name} uses Melee Strike {abilityName} on {target.name}", LoggingLevel.Verbose);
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
