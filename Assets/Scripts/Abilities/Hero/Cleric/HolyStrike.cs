using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Holy Strike", menuName = "Ability/Cleric/Holy Strike")]
public class HolyStrike : Ability
{
    public float BaseStaminaAmount = 25f;
    protected override List<Actor> SelectCastTargets()
    {
        var enemies = owner.m_EnemyManager.GetEnemyList();
        if (enemies.Count == 0)
            return new List<Actor>();

        return new List<Actor> { enemies[Random.Range(0, enemies.Count)] };
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        Actor target = targets[0];
        DamageInfo dmgInfo = new DamageInfo(owner, target, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
        CombatEvents.ApplyDamage(dmgInfo);

        target.ProcessStamina(BaseStaminaAmount * PowerMultiplier() * (1f + scalingFactor * scalingValue));
        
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
