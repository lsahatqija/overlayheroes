using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Ranged Hit", menuName = "Ability/Enemy/Ranged Hit")]
public class EA_RangedHit : Ability
{
    public float BaseDamage = 10f;

    public override void ApplyEffect()
    {
        if (HeroManager.Instance.GetHeroParty().Count == 0)
            return;

        // find random target
        int r = Random.Range(0, HeroManager.Instance.GetHeroParty().Count);
        Actor target = HeroManager.Instance.GetHeroParty()[r];

        if (target != null)
        {
            Logging.Instance.Log($"Enemy {owner.name} uses Ranged Hit {abilityName} on {target.name}", LoggingLevel.Verbose);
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