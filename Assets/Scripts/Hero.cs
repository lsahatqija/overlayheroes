using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using UnityEditor;

public class Hero : MonoBehaviour
{
    [SerializeField] AttributesTable heroAttributes;

    [SerializeField] AttributeList PrimaryAttribute;
    [SerializeField] AttributeList SecondaryAttribute;
    [SerializeField] AttributeList TertiaryAttribute;

    [Range(1, 100)] int currentLevel;
    [Min(0)] int currentXP;
    int BaseXP = 100;
    float XPGrowthFactor = 1.5f;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        AddXP(1000);        
    }

    // Update is called once per frame
    void Update()
    {
        

    }

    #region Leveling
    public void AddXP(int xpToAdd)
    {
        currentXP += xpToAdd;
        CheckLevelUp();
    }

    void CheckLevelUp()
    {
        int requiredXp = (int)(BaseXP * Mathf.Pow(currentLevel, XPGrowthFactor));

        if (currentXP >= requiredXp)
        {
            LevelUp();

            currentLevel++;
            currentXP -= requiredXp;
            CheckLevelUp();
        }
    }

    public void LevelUp()
    {
        // increase primary by 2 levels
        switch (PrimaryAttribute)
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
        switch (SecondaryAttribute)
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
            switch (TertiaryAttribute)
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
    }
    #endregion

    public void Attack()
    {
        Debug.Log("Bonk");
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