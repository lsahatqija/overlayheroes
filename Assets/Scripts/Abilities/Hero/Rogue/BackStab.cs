using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Back Stab", menuName = "Ability/Rogue/Back Stab")]
public class BackStab : Ability
{
    public override bool CheckCondition() => true;

    protected override List<Actor> SelectCastTargets()
    {
        return owner.m_EnemyManager.GetEnemyList().Where(enemy => IsValidTarget(enemy) && enemy.HealthPercentage() < .5f)
            .Take(1).Cast<Actor>().ToList();
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        Actor target = targets[0];

        if (target.HealthPercentage() < .25f)
            scaledDamage *= 3f;

        DamageInfo damageInfo = new DamageInfo(owner, target, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
        CombatEvents.ApplyDamage(damageInfo);

        StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, target, statusEffectType, scaledStatusDamage,
            statusEffectDuration, statusEffectTick, scaledBuildup);
        CombatEvents.ApplyStatus(statusEffectInfo);

        List<Actor> actors = new List<Actor>();
        actors.Add(target);
        ApplyParticleEffect(actors);
    }
}
}
