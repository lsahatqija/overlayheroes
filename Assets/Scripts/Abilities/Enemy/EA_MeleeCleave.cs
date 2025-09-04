using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

[CreateAssetMenu(fileName = "Melee Cleave", menuName = "Ability/Enemy/Melee Cleave")]
public class EA_MeleeCleave : Ability
{
    public float BaseDamage = 10f;

    public override void ApplyEffect()
    {
        // find nearest enemy
        if (HeroManager.Instance.GetHeroParty().Count == 0)
            return;

        List<Actor> targets = new List<Actor>();

        // target two closest heroes
        targets.Add(HeroManager.Instance.GetHeroParty()[0]);
        if (HeroManager.Instance.GetHeroParty().Count > 1)
            targets.Add(HeroManager.Instance.GetHeroParty()[1]);

        foreach (Actor target in targets)
        {
            Logging.Instance.Log($"Enemy {owner.name} uses Melee Cleave {abilityName} on {target.name}", LoggingLevel.Verbose);
            float damage = BaseDamage;
            ActorStats ownerStats = currentStats;
            damage *= ownerStats.s_AttackDamage;

            DamageInfo damageInfo = new DamageInfo(owner, target, damage, ownerStats.s_CriticalChance, ownerStats.s_CriticalDamageMultiplier, ownerStats.s_ArmorPenetration, damageType);
            EventBus.Publish(GameEvent.HeroDamaged, damageInfo);
        }
        ApplyParticleEffect(targets);
    }

    public override bool CheckCondition()
    {
        if (EnemyManager.Instance.GetEnemyList().Count > 0)
            return true;

        return false;
    }
}
