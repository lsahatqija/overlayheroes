using System;
using System.Collections;
using UnityEngine;

public class Actor : MonoBehaviour
{
    public float m_CurrentHealth;
    protected Animator animator;
    protected ActorStats m_CurrentActorStats;
    public bool PreventOneShot = false;
    
    public Actor()
    {
        // EventBus.Subscribe(GameEvent.HeroDamaged, TakeDamage);
    }

    public void TakeDamage(object parameter)
    {
        if (UnityEngine.Random.value < m_CurrentActorStats.s_DodgeChance)
            return;

        DamageInfo damage = parameter as DamageInfo;
        if (damage != null && damage.Target == this.gameObject)
        {
            bool IsCrit = UnityEngine.Random.value < damage.CritChance;
            float finalDamage = IsCrit ? damage.DamageAmount * damage.CritMultiplier : damage.DamageAmount;
            switch (damage.DamageType)
            {
                case DamageType.Physical:
                    finalDamage = Mathf.Clamp(finalDamage / m_CurrentActorStats.s_PhysicalDamageResistance, 1f, finalDamage);
                    break;
                case DamageType.Magic:
                    finalDamage = Mathf.Clamp(finalDamage / m_CurrentActorStats.s_MagicDamageResistance, 1f, finalDamage);
                    break;
                case DamageType.Holy:
                    finalDamage = Mathf.Clamp(finalDamage / m_CurrentActorStats.s_HolyDamageResistance, 1f, finalDamage);
                    break;
                case DamageType.Burn:
                    finalDamage = Mathf.Clamp(finalDamage / m_CurrentActorStats.s_ResistanceBurn, 1f, finalDamage);
                    break;
                case DamageType.Poison:
                    finalDamage = Mathf.Clamp(finalDamage / m_CurrentActorStats.s_ResistancePoison, 1f, finalDamage);
                    break;
                case DamageType.Freeze:
                    finalDamage = Mathf.Clamp(finalDamage / m_CurrentActorStats.s_ResistanceFreeze, 1f, finalDamage);
                    break;
                case DamageType.Shock:
                    finalDamage = Mathf.Clamp(finalDamage / m_CurrentActorStats.s_ResistanceShock, 1f, finalDamage);
                    break;
                case DamageType.Curse:
                    finalDamage = Mathf.Clamp(finalDamage / m_CurrentActorStats.s_ResistanceCurse, 1f, finalDamage);
                    break;
                case DamageType.Bleed:
                    finalDamage = Mathf.Clamp(finalDamage / m_CurrentActorStats.s_ResistanceBleed, 1f, finalDamage);
                    break;
            }       // apply resistances

            if (PreventOneShot && finalDamage >= m_CurrentHealth && m_CurrentHealth > m_CurrentActorStats.s_MaximumHealth * .95f)
            {
                finalDamage = m_CurrentHealth - 1;
            }

            Debug.Log($"{damage.Target.name} took {finalDamage} {damage.DamageType} damage from {damage.Attacker.name}");

            // Apply damage logic here (reduce health, trigger animations, etc.)
            m_CurrentHealth -= finalDamage;
            if (m_CurrentHealth <= 0)
            {
                Die(damage);
            }
        }
    }
    public void Heal(float amount)
    {
        m_CurrentHealth = Mathf.Clamp(m_CurrentHealth + amount, 1f, m_CurrentActorStats.s_MaximumHealth);
    }

    public void Die(object parameter)
    {
        // TODO
        DamageInfo damage = parameter as DamageInfo;
        Debug.Log($"{damage.Target.name} was killed by {damage.Attacker.name}");
    }

    public void TriggerAbilityAnimation(string triggerName, Ability ability)
    {
        animator.SetTrigger(triggerName);
        StartCoroutine(WaitForAnimationFrame(triggerName, ability));
    }

    private IEnumerator WaitForAnimationFrame(string animationName, Ability ability)
    {
        yield return new WaitUntil(() => animator.GetCurrentAnimatorStateInfo(0).IsName(animationName));

        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        float abilityActivationTime = stateInfo.length * 0.5f; // Activate at 50% of the animation
        yield return new WaitForSeconds(abilityActivationTime);

        ability.ApplyEffect();
    }

    public GameObject FindClosestEnemy(float range)
    {
        // Implement logic to find the closest enemy within range
        return null;
    }

    public GameObject FindWoundedAlly()
    {
        // Implement logic to find an ally with missing health
        return null;
    }
}

[Serializable]
public struct ActorStats
{
    public float s_MaximumHealth;
    public float s_HealthRegeneration;
    public float s_AttackDamage;
    public float s_ArmorPenetration;
    public float s_AttackSpeed;
    public float s_CriticalChance;
    public float s_CriticalDamageMultiplier;
    public float s_DodgeChance;
    public float s_MagicEfficiency;
    public float s_HealingEfficiency;
    public float s_MaximumStamina;
    public float s_StaminaRegeneration;
    public float s_BuffDuration;
    public float s_PhysicalDamageResistance;
    public float s_MagicDamageResistance;
    public float s_HolyDamageResistance;
    public float s_ResistanceCurse;
    public float s_ResistanceFreeze;
    public float s_ResistancePoison;
    public float s_ResistanceBurn;
    public float s_ResistanceShock;
    public float s_ResistanceBleed;
    public float s_ItemDropChance;
}