using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Target Curse", menuName = "Ability/Sorceress/Curse Target")]
public class TargetCurse : Ability
{
    public float BaseDamage = 10f;
    public float statusEffectDuration = 10;
    public float statusEffectTick = .5f;

    public override void ApplyEffect()
    {
        int enemyCount = EnemyManager.Instance.GetEnemyList().Count;
        Enemy target = EnemyManager.Instance.GetEnemyAtPosition(Random.Range(0, enemyCount)) as Enemy;
        if (target == null)
            return;

        float damage = BaseDamage;
        damage *= currentStats.s_AttackDamage * (1f + scalingFactor * scalingValue);

        //DamageInfo damageInfo = new DamageInfo(owner, target, damage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, currentStats.s_ArmorPenetration, damageType);
        //EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);

        StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, target, statusEffectType, damage, statusEffectDuration * currentStats.s_BuffDuration, statusEffectTick / currentStats.s_AttackSpeed);
        EventBus.Publish(GameEvent.StatusEffectApplied, statusEffectInfo);

        List<Actor> actors = new List<Actor>();
        actors.Add(target);

        ApplyParticleEffect(actors);
    }

    public override bool CheckCondition()
    {

        if (EnemyManager.Instance.GetEnemyList().Count >= 1)
            return true;

        return false;
    }
}
