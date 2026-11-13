using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Holy Strike", menuName = "Ability/Cleric/Holy Strike")]
public class HolyStrike : Ability
{
    public float BaseStaminaAmount = 25f;
    public override void ApplyEffect()
    {
        Actor target = owner.m_EnemyManager.GetEnemyAtPosition(Random.Range(0, owner.m_EnemyManager.GetEnemyList().Count));

        if (target == null || !target.m_IsAlive)
            return;
        
        DamageInfo dmgInfo = new DamageInfo(owner, target, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
        EventBus.Publish(GameEvent.EnemyDamaged, dmgInfo);

        target.ProcessStamina(BaseStaminaAmount * currentStats.s_MiracleEfficiency * (1f + scalingFactor * scalingValue));
        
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
}
