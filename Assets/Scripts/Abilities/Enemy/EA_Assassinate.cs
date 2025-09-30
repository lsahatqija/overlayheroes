using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

[CreateAssetMenu(fileName = "Assassinate", menuName = "Ability/Enemy/Assassinate")]
[Tooltip("Assassinate the enemy with the lowest health percentage.")]
public class EA_Assassinate : Ability
{
    public override void ApplyEffect()
    {
        // find nearest enemy
        if (HeroManager.Instance.GetHeroParty().Count == 0)
            return;

        int r = Random.Range(0, HeroManager.Instance.GetHeroParty().Count);
        Actor target = HeroManager.Instance.GetHeroParty()[r];

        // target the hero with the lowest health percentage
        foreach (Hero H in HeroManager.Instance.GetHeroParty())
        {
            if (H.HealthPercentage() < target.HealthPercentage())
                target = H;
        }

        if (target != null)
        {
            Logging.Instance.Log($"Enemy {owner.name} uses Assassinate {abilityName} on {target.name}", LoggingLevel.Verbose);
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
        if (EnemyManager.Instance.GetEnemyList().Count > 0)
            return true;

        return false;
    }
}
