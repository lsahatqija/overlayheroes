using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "SoulClaim", menuName = "Ability/Herald/SoulClaim")]
public class SoulClaim : Ability
{
    public override void ApplyEffect()
    {
        Actor target = null;
        // target one random enemy
        target = owner.m_EnemyManager.GetEnemyAtPosition(Random.Range(0, owner.m_EnemyManager.GetEnemyList().Count));

        if (target != null)
        {
            DamageInfo damageInfo = new DamageInfo(owner, target, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            CombatEvents.ApplyDamage(damageInfo);

            StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, target, statusEffectType, scaledStatusDamage,
                statusEffectDuration, statusEffectTick / currentStats.s_AttackSpeed, scaledBuildup);
            CombatEvents.ApplyStatus(statusEffectInfo);

            // also heal owner for quarter the amount
            HealInfo selfHealInfo = new HealInfo(owner, owner, scaledDamage * .25f, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier);
            CombatEvents.ApplyHealing(selfHealInfo);
        }

        List<Actor> actors = new List<Actor>();
        actors.Add(target);
        if (target != owner)
            actors.Add(owner);
        ApplyParticleEffect(actors);
    }

    public override bool CheckCondition()
    {
        if (owner.m_EnemyManager.GetEnemyList().Count >= 1)
            return true;

        return false;
    }
}
}
