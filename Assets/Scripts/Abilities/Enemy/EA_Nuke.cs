using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

[CreateAssetMenu(fileName = "Nuke", menuName = "Ability/Enemy/Nuke")]

public class EA_Nuke : Ability
{
    public float BaseDamage = 10f;

    public override void ApplyEffect()
    {
        if (HeroManager.Instance.GetHeroParty().Count == 0)
            return;

        List<Actor> targets = new List<Actor>();
        foreach (Actor H in HeroManager.Instance.GetHeroParty())
            targets.Add(H);

        foreach (Actor target in targets)
        {
            Logging.Instance.Log($"Enemy {owner.name} uses Nuke {abilityName} on {target.name}", LoggingLevel.Verbose);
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
