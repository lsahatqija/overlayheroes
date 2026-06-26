using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

[CreateAssetMenu(fileName = "Melee Cleave", menuName = "Ability/Enemy/Melee Cleave")]
[Tooltip("Deal damage to two closest heroes.")]
public class EA_MeleeCleave : Ability
{
    public override void ApplyEffect()
    {
        // find nearest enemy
        if (owner.m_HeroManager.GetHeroParty().Count == 0)
            return;

        List<Actor> targets = new List<Actor>();

        // target two closest heroes
        targets.Add(owner.m_HeroManager.GetHeroParty()[0]);
        if (owner.m_HeroManager.GetHeroParty().Count > 1)
            targets.Add(owner.m_HeroManager.GetHeroParty()[1]);

        foreach (Actor target in targets)
        {
            Logging.Instance.Log($"Enemy {owner.name} uses Melee Cleave {abilityName} on {target.name}", LoggingLevel.Verbose);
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
