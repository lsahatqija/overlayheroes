using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Heartpiercer", menuName = "Ability/Ranger/Heartpiercer")]
public class Heartpiercer : Ability
{
    protected override List<Actor> SelectCastTargets()
    {
        return new List<Actor> { owner.m_EnemyManager.GetEnemyList()[Random.value < .5f ? Random.Range(0, owner.m_EnemyManager.GetEnemyList().Count) : owner.m_EnemyManager.GetEnemyList().Count - 1] };
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        Actor target = targets[0];
        DamageInfo damageInfo = new DamageInfo(owner, target, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
        CombatEvents.ApplyDamage(damageInfo);

        StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, target, statusEffectType, scaledStatusDamage,
            statusEffectDuration, statusEffectTick, scaledBuildup);
        CombatEvents.ApplyStatus(statusEffectInfo);

        List<Actor> actors = new List<Actor>();
        actors.Add(target);
        ApplyParticleEffect(actors);
    }

    public override bool CheckCondition()
    {
        if (owner.m_EnemyManager.GetEnemyList().Count > 0)
            return true;

        return false;
    }
}
}
