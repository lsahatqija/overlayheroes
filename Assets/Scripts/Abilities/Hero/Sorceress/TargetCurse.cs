using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Target Curse", menuName = "Ability/Sorceress/Curse Target")]
public class TargetCurse : Ability
{
    public override void ApplyEffect()
    {
        int enemyCount = owner.m_EnemyManager.GetEnemyList().Count;
        Enemy target = owner.m_EnemyManager.GetEnemyAtPosition(Random.Range(0, enemyCount)) as Enemy;
        if (target == null)
            return;

        StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, target, statusEffectType, scaledDamage, 
            statusEffectDuration, statusEffectTick / currentStats.s_AttackSpeed, scaledBuildup);
        EventBus.Publish(GameEvent.StatusEffectApplied, statusEffectInfo);

        List<Actor> actors = new List<Actor>();
        actors.Add(target);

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
