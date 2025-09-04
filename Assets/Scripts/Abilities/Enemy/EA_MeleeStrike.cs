using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Melee Strike", menuName = "Ability/Enemy/Melee Strike")]
public class EA_MeleeStrike : Ability
{
    public float BaseDamage = 10f;

    public override void ApplyEffect()
    {
        Actor target = null;

        // find nearest enemy
        if (HeroManager.Instance.GetHeroParty().Count == 0)
            return;

        target = HeroManager.Instance.GetHeroParty()[0];

        if (target != null)
        {
            Logging.Instance.Log($"Enemy {owner.name} uses Melee Strike {abilityName} on {target.name}", LoggingLevel.Verbose);
            float damage = BaseDamage;
            ActorStats ownerStats = currentStats;
            damage *= ownerStats.s_AttackDamage;

            DamageInfo damageInfo = new DamageInfo(owner, target, damage, ownerStats.s_CriticalChance, ownerStats.s_CriticalDamageMultiplier, ownerStats.s_ArmorPenetration, damageType);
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
