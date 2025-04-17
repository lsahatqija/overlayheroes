using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Knife Throw", menuName = "Ability/Rogue/Knife Throw")]
public class KnifeThrow : Ability
{
    public float BaseDamage = 10f;

    public override void ApplyEffect()
    {
        Actor target = null;

        // find furthest enemy
        target = EnemyManager.Instance.GetEnemyAtPosition(EnemyManager.Instance.GetEnemyList().Count - 1);
        // randomize the target half the time
        if (Random.Range(0f, 1f) < 0.5f)
            target = EnemyManager.Instance.GetEnemyAtPosition(Random.Range(0, EnemyManager.Instance.GetEnemyList().Count));

        if (target != null)
        {
            float damage = BaseDamage;
            //ActorStats ownerStats = owner.GetCurrentStats();
            damage *= currentStats.s_AttackDamage * (1f + scalingFactor * scalingValue);

            DamageInfo damageInfo = new DamageInfo(owner, target, damage, currentStats.s_CriticalChance, currentStats.s_CriticalDamageMultiplier, currentStats.s_ArmorPenetration, damageType);
            EventBus.Publish(GameEvent.EnemyDamaged, damageInfo); 
            
            List<Actor> actors = new List<Actor>();
            actors.Add(target);
            ApplyParticleEffect(actors);
        }
        else
            Logging.Instance.Log($"No valid target found by {owner.name} for Melee Strike");
    }

    public override bool CheckCondition()
    {
        if (EnemyManager.Instance.GetEnemyList().Count > 1)
            return true;

        return false;
    }
}
