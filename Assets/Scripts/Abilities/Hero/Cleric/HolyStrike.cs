using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Holy Strike", menuName = "Ability/Cleric/Holy Strike")]
public class HolyStrike : Ability
{
    public float BaseDamageAmount = 10f;
    public float BaseStaminaAmount = 25f;
    public override void ApplyEffect()
    {
        Actor target = EnemyManager.Instance.GetEnemyAtPosition(Random.Range(0, EnemyManager.Instance.GetEnemyList().Count));

        if (target == null || !target.m_IsAlive)
            return;

        float dmgAmount = BaseDamageAmount;;
        dmgAmount *= currentStats.s_AttackDamage * (1f + scalingFactor * scalingValue);
        DamageInfo dmgInfo = new DamageInfo(owner, target, dmgAmount, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, currentStats.s_ArmorPenetration, damageType);
        EventBus.Publish(GameEvent.EnemyDamaged, dmgInfo);

        target.ProcessStamina(BaseStaminaAmount * currentStats.s_MagicEfficiency * (1f + scalingFactor * scalingValue));
        
        List<Actor> actors = new List<Actor>();
        actors.Add(target);
        ApplyParticleEffect(actors);
    }
    public override bool CheckCondition()
    {
        if (owner.StaminaPercentage() > .5f)
            return true;
        

        return false;
    }
}
