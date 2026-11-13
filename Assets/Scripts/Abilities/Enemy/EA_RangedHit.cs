using UnityEngine;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Ranged Hit", menuName = "Ability/Enemy/Ranged Hit")]
[Tooltip("Deal damage to random hero.")]
public class EA_RangedHit : Ability
{
    public override void ApplyEffect()
    {
        if (owner.m_HeroManager.GetHeroParty().Count == 0)
            return;

        // find random target
        int r = Random.Range(0, owner.m_HeroManager.GetHeroParty().Count);
        Actor target = owner.m_HeroManager.GetHeroParty()[r];

        if (target != null)
        {
            Logging.Instance.Log($"Enemy {owner.name} uses Ranged Hit {abilityName} on {target.name}", LoggingLevel.Verbose);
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
