using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Area Hit", menuName = "Ability/Enemy/Area Hit")]

public class EA_AreaHit : Ability
{
    public float BaseDamage = 10f;

    public override void ApplyEffect()
    {
        if (HeroManager.Instance.GetHeroParty().Count == 0)
            return;

        // find random target
        int r = Random.Range(0, HeroManager.Instance.GetHeroParty().Count - 1);

        List<Actor> targets = new List<Actor>();
        targets.Add(HeroManager.Instance.GetHeroParty()[r]);
        if (HeroManager.Instance.GetHeroParty()[r + 1] != null)
            targets.Add(HeroManager.Instance.GetHeroParty()[r + 1]);

        foreach (Actor target in targets)
        {
            Logging.Instance.Log($"Enemy {owner.name} uses Area Hit {abilityName} on {target.name}", LoggingLevel.Verbose);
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
