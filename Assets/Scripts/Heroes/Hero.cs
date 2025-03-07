using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using UnityEditor;

public class Hero : MonoBehaviour
{
    [SerializeField] HeroData m_heroData; 
    AttributesTable heroAttributes;

    protected HeroStats m_CurrentHeroStats;

    [Range(1, 100)] int currentLevel;
    [Min(0)] int currentXP;
    int requiredXP;
    int BaseXP = 100;
    float XPGrowthFactor = 1.35f;

    public float m_CurrentHealth;


    private Animator animator;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        InitializeHero();
    }

    public void InitializeHero()
    {
        animator = GetComponent<Animator>();

        foreach (var ability in m_heroData.abilities)
        {
            ability.Initialize(this);
        }

        currentLevel = 1;
        currentXP = 0;

        heroAttributes = m_heroData.heroAttributes;
        UpdateStats();
        m_CurrentHealth = m_CurrentHeroStats.s_MaximumHealth;
    }

    #region Leveling
    public void AddXP(int xpToAdd)
    {
        currentXP += xpToAdd;
        CheckLevelUp();
    }

    void CheckLevelUp()
    {
        requiredXP = (int)(BaseXP * Mathf.Pow(currentLevel, XPGrowthFactor));

        if (currentXP >= requiredXP)
        {
            LevelUp();

            currentXP -= requiredXP;
            CheckLevelUp();
        }
    }

    [ContextMenu("Level Up")]
    public void LevelUp()
    {
        currentLevel++;
        // increase primary by 2 levels
        switch (m_heroData.PrimaryAttribute)
        {
            case AttributeList.Vitality:
                heroAttributes.Vitality += 2;
                break;
            case AttributeList.Strength:
                heroAttributes.Strength += 2;
                break;
            case AttributeList.Dexterity:
                heroAttributes.Dexterity += 2;
                break;
            case AttributeList.Intelligence:
                heroAttributes.Intelligence += 2;
                break;
            case AttributeList.Faith:
                heroAttributes.Faith += 2;
                break;
            case AttributeList.Endurance:
                heroAttributes.Endurance += 2;
                break;
            case AttributeList.Willpower:
                heroAttributes.Willpower += 2;
                break;
            case AttributeList.Constitution:
                heroAttributes.Constitution += 2;
                break;
            case AttributeList.Luck:
                heroAttributes.Luck += 2;
                break;
        }

        // increase secondary by 1 level
        switch (m_heroData.SecondaryAttribute)
        {
            case AttributeList.Vitality:
                heroAttributes.Vitality += 1;
                break;
            case AttributeList.Strength:
                heroAttributes.Strength += 1;
                break;
            case AttributeList.Dexterity:
                heroAttributes.Dexterity += 1;
                break;
            case AttributeList.Intelligence:
                heroAttributes.Intelligence += 1;
                break;
            case AttributeList.Faith:
                heroAttributes.Faith += 1;
                break;
            case AttributeList.Endurance:
                heroAttributes.Endurance += 1;
                break;
            case AttributeList.Willpower:
                heroAttributes.Willpower += 1;
                break;
            case AttributeList.Constitution:
                heroAttributes.Constitution += 1;
                break;
            case AttributeList.Luck:
                heroAttributes.Luck += 1;
                break;
        }

        // increase tertiary by 1 every other level
        if (currentLevel % 2 == 0)
        {
            switch (m_heroData.TertiaryAttribute)
            {
                case AttributeList.Vitality:
                    heroAttributes.Vitality += 1;
                    break;
                case AttributeList.Strength:
                    heroAttributes.Strength += 1;
                    break;
                case AttributeList.Dexterity:
                    heroAttributes.Dexterity += 1;
                    break;
                case AttributeList.Intelligence:
                    heroAttributes.Intelligence += 1;
                    break;
                case AttributeList.Faith:
                    heroAttributes.Faith += 1;
                    break;
                case AttributeList.Endurance:
                    heroAttributes.Endurance += 1;
                    break;
                case AttributeList.Willpower:
                    heroAttributes.Willpower += 1;
                    break;
                case AttributeList.Constitution:
                    heroAttributes.Constitution += 1;
                    break;
                case AttributeList.Luck:
                    heroAttributes.Luck += 1;
                    break;
            }

            // also increase vitality in this situation regardless of other attributes
            heroAttributes.Vitality += 1;
        }

        // every 10 levels increase all attributes by 1
        if (currentLevel % 10 == 0)
        {
            heroAttributes.Vitality += 1;
            heroAttributes.Strength += 1;
            heroAttributes.Dexterity += 1;
            heroAttributes.Intelligence += 1;
            heroAttributes.Faith += 1;
            heroAttributes.Endurance += 1;
            heroAttributes.Willpower += 1;
            heroAttributes.Constitution += 1;
            heroAttributes.Luck += 1;
        }

        UpdateStats();
    }
    #endregion

    public void UpdateStats()
    {
        // Max health only governed by Vitality
        m_CurrentHeroStats.s_MaximumHealth = 100 + 10 * heroAttributes.Vitality;
        m_CurrentHeroStats.s_HealthRegeneration = 0 + .75f * heroAttributes.Vitality + 0.5f * heroAttributes.Willpower + 0.5f * heroAttributes.Constitution;


        m_CurrentHeroStats.s_AttackDamage = 1f + .1f * heroAttributes.Strength;
        m_CurrentHeroStats.s_ArmorPenetration = 0f + .01f * heroAttributes.Strength + .01f * heroAttributes.Intelligence;
        m_CurrentHeroStats.s_AttackSpeed = 1f + .01f * heroAttributes.Dexterity;
        m_CurrentHeroStats.s_CriticalChance = .01f + .01f * heroAttributes.Dexterity + .01f * heroAttributes.Intelligence + .02f * heroAttributes.Luck;
        m_CurrentHeroStats.s_CriticalDamageMultiplier = 1f + .01f * heroAttributes.Strength + .01f * heroAttributes.Faith + .02f * heroAttributes.Willpower;
        
        m_CurrentHeroStats.s_MagicDamage = 1f + .1f * heroAttributes.Intelligence + .1f * heroAttributes.Faith;
        m_CurrentHeroStats.s_SpellEfficiency = 1f + .1f * heroAttributes.Endurance + .1f * heroAttributes.Willpower;

        m_CurrentHeroStats.s_DodgeChance = 0f + .01f * heroAttributes.Dexterity + .02f * heroAttributes.Luck;        
        
        m_CurrentHeroStats.s_HealingEfficiency = 1f + .1f * heroAttributes.Faith + .1f * heroAttributes.Constitution;
        m_CurrentHeroStats.s_MaximumStamina = 100 + 10f * heroAttributes.Endurance;
        m_CurrentHeroStats.s_StaminaRegeneration = 1 + 1.5f * heroAttributes.Endurance + 0.5f * heroAttributes.Constitution;
        m_CurrentHeroStats.s_BuffDuration = 60f + 2.5f * heroAttributes.Willpower;

        m_CurrentHeroStats.s_ResistanceCurse = 0f + 2.5f * heroAttributes.Willpower + 1.5f * heroAttributes.Constitution;
        m_CurrentHeroStats.s_ResistanceBleed = 0f + 2.5f * heroAttributes.Endurance + 1.5f * heroAttributes.Constitution;
        m_CurrentHeroStats.s_ResistanceBurn = 0f + 2.5f * heroAttributes.Faith + 1.5f * heroAttributes.Constitution;
        m_CurrentHeroStats.s_ResistancePoison = 0f + 2.5f * heroAttributes.Intelligence + 1.5f * heroAttributes.Constitution;
        m_CurrentHeroStats.s_ResistanceShock = 0f + 2.5f * heroAttributes.Dexterity + 1.5f * heroAttributes.Constitution;
        m_CurrentHeroStats.s_ResistanceFreeze = 0f + 2.5f * heroAttributes.Strength + 1.5f * heroAttributes.Constitution;

        m_CurrentHeroStats.s_ItemDropChance = .01f + .01f * heroAttributes.Luck;
    }

    public void CastAbility()
    {
        foreach (var ability in m_heroData.abilities)
        {
            if (ability.CanUse())
            {
                ability.Use();
                break;
            }
        }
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

    public void TakeDamage(float damage)
    {
        m_CurrentHealth -= damage;
        if (m_CurrentHealth <= 0)
            Die();
    }

    public void Heal(float amount)
    {
        m_CurrentHealth = Mathf.Clamp(m_CurrentHealth + amount, 1f, m_CurrentHeroStats.s_MaximumHealth);
    }

    public void Die()
    {
        // TODO
    }
}

[Serializable]
public struct AttributesTable
{
    [Range(1, 100)] public int Vitality;
    [Range(1, 100)] public int Strength;
    [Range(1, 100)] public int Dexterity;
    [Range(1, 100)] public int Intelligence;
    [Range(1, 100)] public int Faith;
    [Range(1, 100)] public int Endurance;
    [Range(1, 100)] public int Willpower;
    [Range(1, 100)] public int Constitution;
    [Range(1, 100)] public int Luck;
}

public enum AttributeList
{
    None,
    Vitality,
    Strength,
    Dexterity,
    Intelligence,
    Faith,
    Endurance,
    Willpower,
    Constitution,
    Luck
}

[Serializable]
public struct HeroStats
{
    public float s_MaximumHealth;
    public float s_HealthRegeneration;
    public float s_AttackDamage;
    public float s_ArmorPenetration;
    public float s_AttackSpeed;
    public float s_CriticalChance;
    public float s_CriticalDamageMultiplier;
    public float s_DodgeChance;
    public float s_MagicDamage;
    public float s_SpellEfficiency;
    public float s_HealingEfficiency;
    public float s_MaximumStamina;
    public float s_StaminaRegeneration;
    public float s_BuffDuration;
    public float s_ResistanceCurse;
    public float s_ResistanceFreeze;
    public float s_ResistancePoison;
    public float s_ResistanceBurn;
    public float s_ResistanceShock;
    public float s_ResistanceBleed;
    public float s_ItemDropChance;
}