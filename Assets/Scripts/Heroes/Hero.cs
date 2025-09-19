using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using UnityEditor;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class Hero : Actor
{
    [SerializeField] HeroData m_heroData;

    [Range(1, 100)] int currentLevel;
    [Min(0)] int currentXP;
    int requiredXP;
    int BaseXP = 100;
    float XPGrowthFactor = 1.15f;

    public int currentPosition;

    Button levelUpButton;
    [SerializeField] TextMeshProUGUI levelText;
    [SerializeField] TextMeshProUGUI quipText;
    Coroutine quipCoroutine;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        InitializeActor();
    }

    public override void InitializeActor()
    {
        base.InitializeActor();
        //animator = GetComponent<Animator>();
        m_Abilities = m_heroData.abilities;
        InitializeAbilities();

        foreach (var ability in m_Abilities)
        {
            ability.Initialize(this);
        }

        currentLevel = 1;
        currentXP = 0;
        requiredXP = (int)(BaseXP * Mathf.Pow(currentLevel, XPGrowthFactor));

        heroAttributes = m_heroData.heroAttributes;
        PreventOneShot = true;
        m_IsAlive = true;
        UpdateStats();

        // Subcribe to events here
        // EventBus.Subscribe(GameEvent.HeroDamaged, TakeDamage);
        EventBus.Subscribe(GameEvent.HeroHealed, Heal);
        EventBus.Subscribe(GameEvent.HeroDied, Deinitialize);

        levelUpButton = GetComponentInChildren<Button>();

        SetQuipText(m_heroData.spawnQuip);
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
        SetActorSprite(ActorSpriteState.LevelUp);
        currentLevel++;
        // increase primary every 1st and 2nd level
        if (currentLevel % 5 == 1 || currentLevel % 5 == 2)
        {        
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
        }

        // increase secondary every 3rd level
        if (currentLevel % 5 == 3)
        {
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
        }

        // increase tertiary every 4th level
        if (currentLevel % 5 == 4)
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
        }

        // increase vitality every 5th level
        if (currentLevel % 5 == 4)
        {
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

        EventBus.Publish(GameEvent.HeroLeveledUp, this);
        SetQuipText(m_heroData.levelupQuip);
    }
    #endregion

    public void UpdateStats()
    {
        requiredXP = (int)(BaseXP * Mathf.Pow(currentLevel, XPGrowthFactor));

        // Max health only governed by Vitality
        m_CurrentActorStats.s_MaximumHealth = m_BaseActorStats.s_MaximumHealth + 2.25f * heroAttributes.Vitality;
        m_CurrentActorStats.s_HealthRegeneration = m_BaseActorStats.s_HealthRegeneration + .01f * heroAttributes.Vitality + 0.01f * heroAttributes.Willpower + 0.01f * heroAttributes.Constitution;

        m_CurrentActorStats.s_AttackDamage = m_BaseActorStats.s_AttackDamage + .01f * heroAttributes.Strength;
        m_CurrentActorStats.s_ArmorPenetration = m_BaseActorStats.s_ArmorPenetration + .01f * heroAttributes.Strength + .01f * heroAttributes.Intelligence;
        m_CurrentActorStats.s_AttackSpeed = m_BaseActorStats.s_AttackSpeed + .01f * heroAttributes.Dexterity;
        m_CurrentActorStats.s_CriticalChance = m_BaseActorStats.s_CriticalChance + .01f * heroAttributes.Dexterity + .01f * heroAttributes.Intelligence + .02f * heroAttributes.Luck;
        m_CurrentActorStats.s_CriticalDamageMultiplier = m_BaseActorStats.s_CriticalDamageMultiplier + .01f * heroAttributes.Strength + .01f * heroAttributes.Faith + .02f * heroAttributes.Willpower;
        
        m_CurrentActorStats.s_MagicEfficiency = m_BaseActorStats.s_MagicEfficiency + .01f * heroAttributes.Intelligence + .01f * heroAttributes.Faith;

        m_CurrentActorStats.s_DodgeChance = Mathf.Clamp(m_BaseActorStats.s_DodgeChance + .01f * heroAttributes.Dexterity + .02f * heroAttributes.Luck, 0f, .8f);    // dodge chance capped at 80%
                
        m_CurrentActorStats.s_HealingEfficiency = m_BaseActorStats.s_HealingEfficiency + .01f * heroAttributes.Faith + .01f * heroAttributes.Constitution;
        m_CurrentActorStats.s_MaximumStamina = m_BaseActorStats.s_MaximumStamina + 2.25f * heroAttributes.Endurance;
        m_CurrentActorStats.s_StaminaRegeneration = m_BaseActorStats.s_StaminaRegeneration + .25f * heroAttributes.Endurance + 0.25f * heroAttributes.Constitution;
        m_CurrentActorStats.s_BuffDuration = m_BaseActorStats.s_BuffDuration + .25f * heroAttributes.Willpower;

        m_CurrentActorStats.s_PhysicalDamageResistance = m_BaseActorStats.s_PhysicalDamageResistance + .1f * heroAttributes.Constitution;     // divide incoming physical damage by this
        m_CurrentActorStats.s_MagicDamageResistance = m_BaseActorStats.s_MagicDamageResistance + .1f * heroAttributes.Intelligence;        // divide incoming magical damage by this
        m_CurrentActorStats.s_HolyDamageResistance = m_BaseActorStats.s_HolyDamageResistance + .1f * heroAttributes.Faith;         // divide incoming holy damage by this

        m_CurrentActorStats.s_ResistanceCurse = m_BaseActorStats.s_ResistanceCurse + 2.5f * heroAttributes.Willpower + 1.5f * heroAttributes.Constitution;
        m_CurrentActorStats.s_ResistanceBleed = m_BaseActorStats.s_ResistanceBleed + 2.5f * heroAttributes.Endurance + 1.5f * heroAttributes.Constitution;
        m_CurrentActorStats.s_ResistanceBurn = m_BaseActorStats.s_ResistanceBurn + 2.5f * heroAttributes.Faith + 1.5f * heroAttributes.Constitution;
        m_CurrentActorStats.s_ResistancePoison = m_BaseActorStats.s_ResistancePoison + 2.5f * heroAttributes.Intelligence + 1.5f * heroAttributes.Constitution;
        m_CurrentActorStats.s_ResistanceShock = m_BaseActorStats.s_ResistanceShock + 2.5f * heroAttributes.Dexterity + 1.5f * heroAttributes.Constitution;
        m_CurrentActorStats.s_ResistanceFreeze = m_BaseActorStats.s_ResistanceFreeze + 2.5f * heroAttributes.Strength + 1.5f * heroAttributes.Constitution;

        m_CurrentActorStats.s_ItemDropChance = m_BaseActorStats.s_ItemDropChance + .01f * heroAttributes.Luck;

        m_CurrentHealth = m_CurrentActorStats.s_MaximumHealth;
        m_CurrentStamina = m_CurrentActorStats.s_MaximumStamina;

        if (levelText != null)
            levelText.SetText($"Lv {currentLevel}");
    }

    public override void Die(object parameter)
    {
        base.Die(parameter);

        EventBus.Publish(GameEvent.HeroDied, parameter);

        SetQuipText(m_heroData.deathQuip);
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

    public int GetRequiredXP()
    {
        return requiredXP;
    }

    public void RequestLevelUp()
    {
        HeroManager.Instance.LevelUpHero(this);
    }

    public void ToggleLevelUpButton(float xpAvailable)
    {
        if (levelUpButton == null)
            return;

        if (xpAvailable >= requiredXP)
        {
            //levelUpButton.gameObject.SetActive(true);
            levelUpButton.interactable = true;
        }
        else
        {
            //levelUpButton.gameObject.SetActive(false);
            levelUpButton.interactable = false;
        }
    }

    public HeroData GetHeroData()
    {
        return m_heroData;
    }

    public void SetQuipText(List<string> quipSet)
    {
        if (quipText == null || quipSet.Count == 0)
            return;
        
        int randomIndex = UnityEngine.Random.Range(0, quipSet.Count);

        if (quipCoroutine != null)
            StopCoroutine(quipCoroutine);
        quipCoroutine = StartCoroutine(QuipRoutine(quipSet[randomIndex]));
    }

    IEnumerator QuipRoutine(string txt)
    {
        quipText.SetText(txt);
        yield return new WaitForSeconds(3f);
        quipText.SetText("");
    }
}