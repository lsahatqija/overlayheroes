using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using UnityEditor;
using UnityEngine.EventSystems;

public class Hero : Actor
{
    [SerializeField] HeroData m_heroData;

    [Range(1, 100)] int currentLevel;
    [Min(0)] int currentXP;
    int requiredXP;
    int BaseXP = 100;
    float XPGrowthFactor = 1.35f;

    public int currentPosition;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        InitializeActor();
    }

    public override void InitializeActor()
    {
        base.InitializeActor();
        animator = GetComponent<Animator>();
        m_Abilities = m_heroData.abilities;

        foreach (var ability in m_Abilities)
        {
            ability.Initialize(this);
        }

        currentLevel = 1;
        currentXP = 0;

        heroAttributes = m_heroData.heroAttributes;
        UpdateStats();
        m_CurrentHealth = m_CurrentActorStats.s_MaximumHealth;
        m_CurrentStamina = m_CurrentActorStats.s_MaximumStamina;
        PreventOneShot = true;
        m_IsAlive = true;

        // Subcribe to events here
        // EventBus.Subscribe(GameEvent.HeroDamaged, TakeDamage);
        EventBus.Subscribe(GameEvent.HeroHealed, Heal);
        EventBus.Subscribe(GameEvent.HeroDied, Deinitialize);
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
        m_CurrentActorStats.s_MaximumHealth = 100 + 10 * heroAttributes.Vitality;
        m_CurrentActorStats.s_HealthRegeneration = 0 + .1f * heroAttributes.Vitality + 0.1f * heroAttributes.Willpower + 0.1f * heroAttributes.Constitution;

        m_CurrentActorStats.s_AttackDamage = 1f + .1f * heroAttributes.Strength;
        m_CurrentActorStats.s_ArmorPenetration = 0f + .01f * heroAttributes.Strength + .01f * heroAttributes.Intelligence;
        m_CurrentActorStats.s_AttackSpeed = 1f + .01f * heroAttributes.Dexterity;
        m_CurrentActorStats.s_CriticalChance = .01f + .01f * heroAttributes.Dexterity + .01f * heroAttributes.Intelligence + .02f * heroAttributes.Luck;
        m_CurrentActorStats.s_CriticalDamageMultiplier = 1f + .01f * heroAttributes.Strength + .01f * heroAttributes.Faith + .02f * heroAttributes.Willpower;
        
        m_CurrentActorStats.s_MagicEfficiency = 1f + .1f * heroAttributes.Intelligence + .1f * heroAttributes.Faith;

        m_CurrentActorStats.s_DodgeChance = Mathf.Clamp(0f + .01f * heroAttributes.Dexterity + .02f * heroAttributes.Luck, 0f, .8f);    // dodge chance capped at 80%
                
        m_CurrentActorStats.s_HealingEfficiency = 1f + .1f * heroAttributes.Faith + .1f * heroAttributes.Constitution;
        m_CurrentActorStats.s_MaximumStamina = 100 + 10f * heroAttributes.Endurance;
        m_CurrentActorStats.s_StaminaRegeneration = 1 + .25f * heroAttributes.Endurance + 0.25f * heroAttributes.Constitution;
        m_CurrentActorStats.s_BuffDuration = 60f + 2.5f * heroAttributes.Willpower;

        m_CurrentActorStats.s_PhysicalDamageResistance = 1f + .1f * heroAttributes.Constitution;     // divide incoming physical damage by this
        m_CurrentActorStats.s_MagicDamageResistance = 1f + .1f * heroAttributes.Intelligence;        // divide incoming magical damage by this
        m_CurrentActorStats.s_HolyDamageResistance = 1f + .1f * heroAttributes.Faith;         // divide incoming holy damage by this

        m_CurrentActorStats.s_ResistanceCurse = 0f + 2.5f * heroAttributes.Willpower + 1.5f * heroAttributes.Constitution;
        m_CurrentActorStats.s_ResistanceBleed = 0f + 2.5f * heroAttributes.Endurance + 1.5f * heroAttributes.Constitution;
        m_CurrentActorStats.s_ResistanceBurn = 0f + 2.5f * heroAttributes.Faith + 1.5f * heroAttributes.Constitution;
        m_CurrentActorStats.s_ResistancePoison = 0f + 2.5f * heroAttributes.Intelligence + 1.5f * heroAttributes.Constitution;
        m_CurrentActorStats.s_ResistanceShock = 0f + 2.5f * heroAttributes.Dexterity + 1.5f * heroAttributes.Constitution;
        m_CurrentActorStats.s_ResistanceFreeze = 0f + 2.5f * heroAttributes.Strength + 1.5f * heroAttributes.Constitution;

        m_CurrentActorStats.s_ItemDropChance = .01f + .01f * heroAttributes.Luck;
    }

    public override void Die(object parameter)
    {
        base.Die(parameter);

        EventBus.Publish(GameEvent.HeroDied, this);
    }

    public override void Deinitialize(object parameter)
    {
        EventBus.Unsubscribe(GameEvent.HeroDamaged, TakeDamage);
        EventBus.Unsubscribe(GameEvent.HeroHealed, Heal);
        EventBus.Unsubscribe(GameEvent.HeroDied, Deinitialize);
    }

    public int GetPreferredPosition()
    {
        return m_heroData.positionPreference;
    }
}