using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

[CreateAssetMenu(fileName = "BlastCharge", menuName = "Ability/Warden/BlastCharge")]
public class BlastCharge : Ability
{
    public override void ApplyEffect()
    {
        // target two random enemies. if only 2 enemies, target 1 and double the damage
        List<Actor> targets = new List<Actor>();

        if (EnemyManager.Instance.GetEnemyList().Count == 1)
        {
            targets.Add(EnemyManager.Instance.GetEnemyAtPosition(0));
        }
        else
        {
            int firstTargetIndex = Random.Range(1, EnemyManager.Instance.GetEnemyList().Count);
            targets.Add(EnemyManager.Instance.GetEnemyAtPosition(firstTargetIndex));
            targets.Add(EnemyManager.Instance.GetEnemyAtPosition(firstTargetIndex - 1));
        }

        foreach (Actor enemy in targets)
        {
            DamageInfo damageInfo = new DamageInfo(owner, enemy, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);

            StatusEffectInfo statusEffectInfo = new StatusEffectInfo(owner, enemy, statusEffectType, scaledStatusDamage,
                statusEffectDuration, statusEffectTick / currentStats.s_AttackSpeed, scaledBuildup);
            EventBus.Publish(GameEvent.StatusEffectApplied, statusEffectInfo);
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
