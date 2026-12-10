using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OverlayHeroes.Runtime
{

public class HeroDetailAbility : MonoBehaviour
{
    [SerializeField] Image abilityIcon;
    [SerializeField] TextMeshProUGUI abilityName;
    //[SerializeField] TextMeshProUGUI abilityCooldown;
    //[SerializeField] TextMeshProUGUI abilityStaminaCost;
    [SerializeField] TextMeshProUGUI abilityDamageType;
    [SerializeField] TextMeshProUGUI abilityStatusEffect;
    [SerializeField] TextMeshProUGUI abilityScaling;

    public void SetAbility(Ability ability)
    {
        if (abilityIcon != null && ability.icon != null) abilityIcon.sprite = ability.icon;
        if (abilityName != null) abilityName.text = ability.abilityName;
        if (abilityDamageType != null) abilityDamageType.text = SetDamageTypeText(ability);
        if (abilityStatusEffect != null) abilityStatusEffect.text = SetStatusEffectText(ability);
        if (abilityScaling != null) abilityScaling.text = SetScalingText(ability);
    }

    string SetDamageTypeText(Ability ability)
    {
        if (!ability.damage.enabled)
            return ability.healing.enabled ? $"Heal\n{ability.healing.amount}" : "";

        string damageType = "";
        switch (ability.damage.type)
        {
            case DamageType.Physical:
                damageType = "PHY";
                break;
            case DamageType.Arcane:
                damageType = "ARC";
                break;
            case DamageType.Holy:
                damageType = "HOL";
                break;
            case DamageType.Poison:
                damageType = "PSN";
                break;
            case DamageType.Freeze:
                damageType = "FRZ";
                break;
            case DamageType.Curse:
                damageType = "CRS";
                break;
            case DamageType.Bleed:
                damageType = "BLD";
                break;
            default:
                damageType = " ";
                break;
        }

        return $"{damageType}\n{ability.damage.amount}";
    }

    string SetStatusEffectText(Ability ability)
    {
        if (ability.timedModifiers.enabled)
            return ability.timedModifiers.Describe();

        if (!ability.status.enabled || ability.status.type == StatusEffectType.None)
            return " ";

        string statusEffect = "";

        switch (ability.status.type)
        {
            case StatusEffectType.Poison:
                statusEffect = "PSN";
                break;
            case StatusEffectType.Freeze:
                statusEffect = "FRZ";
                break;
            case StatusEffectType.Curse:
                statusEffect = "CRS";
                break;
            case StatusEffectType.Bleed:
                statusEffect = "BLD";
                break;
            default:
                statusEffect = " ";
                break;
        }

        return $"{statusEffect}\n{ability.status.buildup}%";
    }

    string SetScalingText(Ability ability)
    {
        if (ability.scalingAttribute == AttributeList.None || ability.scalingFactor <= 0f)
            return " ";

        string scalingAttribute = "";
        switch (ability.scalingAttribute)
        {
            case AttributeList.Vitality:
                scalingAttribute = "VIT";
                break;
            case AttributeList.Strength:
                scalingAttribute = "STR";
                break;
            case AttributeList.Dexterity:
                scalingAttribute = "DEX";
                break;
            case AttributeList.Intelligence:
                scalingAttribute = "INT";
                break;
            case AttributeList.Faith:
                scalingAttribute = "FAI";
                break;
            case AttributeList.Endurance:
                scalingAttribute = "END";
                break;
            case AttributeList.Willpower:
                scalingAttribute = "WIL";
                break;
            case AttributeList.Constitution:
                scalingAttribute = "CON";
                break;
            case AttributeList.Luck:
                scalingAttribute = "LCK";
                break;
        }

        string scalingFactor = "D";
        if (ability.scalingFactor >= 0.12f)
            scalingFactor = "S";
        else if (ability.scalingFactor >= 0.09f)
            scalingFactor = "A";
        else if (ability.scalingFactor >= 0.06f)
            scalingFactor = "B";
        else if (ability.scalingFactor >= 0.03f)
            scalingFactor = "C";

        return $"{scalingAttribute}\n{scalingFactor}";
    }
}
}
