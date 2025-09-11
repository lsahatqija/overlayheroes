using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

[CreateAssetMenu(fileName = "Shield Bash", menuName = "Ability/Knight/Shield Bash")]
public class ShieldBash : Ability
{
    public float BaseDamage = 10f;
    public float BaseStaminaAmount = 25f;

    public override void ApplyEffect()
    {
        float damage = BaseDamage;
        // target two random enemies. if only 2 enemies, target 1 and double the damage
        List<Actor> targets = new List<Actor>();
        targets.Add(EnemyManager.Instance.GetEnemyList()[0]);
        if (EnemyManager.Instance.GetEnemyList().Count > 1)
            targets.Add(EnemyManager.Instance.GetEnemyList()[1]);

        foreach (Actor enemy in targets)
        {
            DamageInfo damageInfo = new DamageInfo(owner, enemy, damage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, currentStats.s_ArmorPenetration, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo);
            enemy.ProcessStamina(BaseStaminaAmount * currentStats.s_AttackDamage * (1f + scalingFactor * scalingValue));
        }
        ApplyParticleEffect(targets);
    }

    public override bool CheckCondition()
    {
        if (EnemyManager.Instance.GetEnemyList().Count > 1)
            return true;

        return false;
    }
}