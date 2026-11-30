using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Shield Bash", menuName = "Ability/Knight/Shield Bash")]
public class ShieldBash : Ability
{
    public float BaseStaminaAmount = 25f;

    protected override List<Actor> SelectCastTargets()
    {
        return owner.m_EnemyManager.GetEnemyList().Take(2).Cast<Actor>().ToList();
    }

    protected override void ApplyEffect(List<Actor> targets, IReadOnlyList<Actor> lockedTargets)
    {
        foreach (Actor enemy in targets)
        {
            DamageInfo damageInfo = new DamageInfo(owner, enemy, scaledDamage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, damageType);
            CombatEvents.ApplyDamage(damageInfo);
            enemy.ProcessStamina(BaseStaminaAmount * PowerMultiplier() * (1f + scalingFactor * scalingValue));
        }
        ApplyParticleEffect(targets);
    }

    public override bool CheckCondition()
    {
        if (owner.m_EnemyManager.GetEnemyList().Count > 1)
            return true;

        return false;
    }
}
}
