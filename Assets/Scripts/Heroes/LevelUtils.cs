using System.Collections.Generic;
using UnityEngine;

public static class LevelUtils
{
    public static ActorStats LevelActorStats(ActorStats baseStats, Attributes heroAttributes, int level)
    {
        ActorStats curStats = new ActorStats();

        curStats.s_MaximumHealth = baseStats.s_MaximumHealth + 2.5f * heroAttributes.Vitality + 1.5f * level;
        curStats.s_HealthRegeneration = baseStats.s_HealthRegeneration + .01f * heroAttributes.Vitality + 0.01f * heroAttributes.Willpower;

        curStats.s_AttackDamage = baseStats.s_AttackDamage + .01f * heroAttributes.Strength + .01f * level;
        curStats.s_AttackSpeed = baseStats.s_AttackSpeed + .01f * heroAttributes.Dexterity;
        curStats.s_CriticalChance = baseStats.s_CriticalChance + .01f * heroAttributes.Intelligence + .02f * heroAttributes.Luck;
        curStats.s_CriticalDamageMultiplier = baseStats.s_CriticalDamageMultiplier + .01f * heroAttributes.Faith;

        curStats.s_MagicEfficiency = baseStats.s_MagicEfficiency + .01f * heroAttributes.Intelligence;

        curStats.s_DodgeChance = Mathf.Clamp(baseStats.s_DodgeChance + .01f * heroAttributes.Dexterity + .02f * heroAttributes.Luck, 0f, .8f);    // dodge chance capped at 80%

        curStats.s_HealingEfficiency = baseStats.s_HealingEfficiency + .01f * heroAttributes.Faith;

        curStats.s_MaximumStamina = baseStats.s_MaximumStamina + 1.5f * heroAttributes.Endurance;
        curStats.s_StaminaRegeneration = baseStats.s_StaminaRegeneration + .01f * heroAttributes.Endurance + 0.01f * heroAttributes.Constitution;

        curStats.s_BuffDuration = baseStats.s_BuffDuration + .5f * heroAttributes.Willpower;

        curStats.s_PhysicalDamageResistance = baseStats.s_PhysicalDamageResistance + 1f * heroAttributes.Willpower + .1f * heroAttributes.Strength;     // divide incoming physical damage by this
        curStats.s_ArcaneDamageResistance = baseStats.s_ArcaneDamageResistance + 1f * heroAttributes.Willpower + .1f * heroAttributes.Intelligence;        // divide incoming magical damage by this
        curStats.s_HolyDamageResistance = baseStats.s_HolyDamageResistance + 1f * heroAttributes.Willpower + .1f * heroAttributes.Faith;         // divide incoming holy damage by this

        curStats.s_ResistanceCurse = baseStats.s_ResistanceCurse + 0.5f * heroAttributes.Intelligence + 1.5f * heroAttributes.Constitution;
        curStats.s_ResistanceBleed = baseStats.s_ResistanceBleed + 0.5f * heroAttributes.Faith + 1.5f * heroAttributes.Constitution;
        curStats.s_ResistancePoison = baseStats.s_ResistancePoison + 0.5f * heroAttributes.Strength + 1.5f * heroAttributes.Constitution;
        curStats.s_ResistanceFreeze = baseStats.s_ResistanceFreeze + 0.5f * heroAttributes.Dexterity + 1.5f * heroAttributes.Constitution;

        curStats.s_ItemDropChance = baseStats.s_ItemDropChance + .01f * heroAttributes.Luck;

        return curStats;
    }

    public static Attributes LevelAttributes(Attributes baseAttributes, int level, AttributeList primary, AttributeList secondary, AttributeList tertiary)
    {
        Attributes curAtts = new Attributes();

        // increase primary every level
        switch (primary)
        {
            case AttributeList.Vitality:
                curAtts.Vitality = baseAttributes.Vitality + level;
                break;
            case AttributeList.Strength:
                curAtts.Strength = baseAttributes.Strength + level;
                break;
            case AttributeList.Dexterity:
                curAtts.Dexterity = baseAttributes.Dexterity + level;
                break;
            case AttributeList.Intelligence:
                curAtts.Intelligence = baseAttributes.Intelligence + level;
                break;
            case AttributeList.Faith:
                curAtts.Faith = baseAttributes.Faith + level;
                break;
            case AttributeList.Endurance:
                curAtts.Endurance = baseAttributes.Endurance + level;
                break;
            case AttributeList.Willpower:
                curAtts.Willpower = baseAttributes.Willpower + level;
                break;
            case AttributeList.Constitution:
                curAtts.Constitution = baseAttributes.Constitution + level;
                break;
            case AttributeList.Luck:
                curAtts.Luck = baseAttributes.Luck + level;
                break;
        }

        // increase secondary every 2nd level
        int secondaryIncreases = level / 2 + level % 2;
        switch (secondary)
        {
            case AttributeList.Vitality:
                curAtts.Vitality = baseAttributes.Vitality + secondaryIncreases;
                break;
            case AttributeList.Strength:
                curAtts.Strength = baseAttributes.Strength + secondaryIncreases;
                break;
            case AttributeList.Dexterity:
                curAtts.Dexterity = baseAttributes.Dexterity + secondaryIncreases;
                break;
            case AttributeList.Intelligence:
                curAtts.Intelligence = baseAttributes.Intelligence + secondaryIncreases;
                break;
            case AttributeList.Faith:
                curAtts.Faith = baseAttributes.Faith + secondaryIncreases;
                break;
            case AttributeList.Endurance:
                curAtts.Endurance = baseAttributes.Endurance + secondaryIncreases;
                break;
            case AttributeList.Willpower:
                curAtts.Willpower = baseAttributes.Willpower + secondaryIncreases;
                break;
            case AttributeList.Constitution:
                curAtts.Constitution = baseAttributes.Constitution + secondaryIncreases;
                break;
            case AttributeList.Luck:
                curAtts.Luck = baseAttributes.Luck + secondaryIncreases;
                break;
        }


        // increase tertiary every 3rd level
        int tertiaryIncreases = level / 3 + (level % 3 == 2 ? 1 : 0);
        switch (tertiary)
        {
            case AttributeList.Vitality:
                curAtts.Vitality = baseAttributes.Vitality + tertiaryIncreases;
                break;
            case AttributeList.Strength:
                curAtts.Strength = baseAttributes.Strength + tertiaryIncreases;
                break;
            case AttributeList.Dexterity:
                curAtts.Dexterity = baseAttributes.Dexterity + tertiaryIncreases;
                break;
            case AttributeList.Intelligence:
                curAtts.Intelligence = baseAttributes.Intelligence + tertiaryIncreases;
                break;
            case AttributeList.Faith:
                curAtts.Faith = baseAttributes.Faith + tertiaryIncreases;
                break;
            case AttributeList.Endurance:
                curAtts.Endurance = baseAttributes.Endurance + tertiaryIncreases;
                break;
            case AttributeList.Willpower:
                curAtts.Willpower = baseAttributes.Willpower + tertiaryIncreases;
                break;
            case AttributeList.Constitution:
                curAtts.Constitution = baseAttributes.Constitution + tertiaryIncreases;
                break;
            case AttributeList.Luck:
                curAtts.Luck = baseAttributes.Luck + tertiaryIncreases;
                break;
        }

        // every 10 levels increase all attributes by 1
        curAtts.Vitality = baseAttributes.Vitality + level / 10;
        curAtts.Strength = baseAttributes.Strength + level / 10;
        curAtts.Dexterity = baseAttributes.Dexterity + level / 10;
        curAtts.Intelligence = baseAttributes.Intelligence + level / 10;
        curAtts.Faith = baseAttributes.Faith + level / 10;
        curAtts.Endurance = baseAttributes.Endurance + level / 10;
        curAtts.Willpower = baseAttributes.Willpower + level / 10;
        curAtts.Constitution = baseAttributes.Constitution + level / 10;
        curAtts.Luck = baseAttributes.Luck + level / 10;

        Logging.Instance.Log($"Final attributes at level {level}: VIT {curAtts.Vitality}, STR {curAtts.Strength}, DEX {curAtts.Dexterity}, INT {curAtts.Intelligence}, FAI {curAtts.Faith}, END {curAtts.Endurance}, WIL {curAtts.Willpower}, CON {curAtts.Constitution}, LCK {curAtts.Luck}", LoggingLevel.Verbose);

        return curAtts;
    }


    public static Attributes LevelAttributesGeneric(Attributes baseAttributes, int level)
    {
        Attributes curAtts = new Attributes();

        // every 5 levels increase all attributes by 1
        int cutoff = 5;
        curAtts.Vitality = baseAttributes.Vitality + level / cutoff;
        curAtts.Strength = baseAttributes.Strength + level / cutoff;
        curAtts.Dexterity = baseAttributes.Dexterity + level / cutoff;
        curAtts.Intelligence = baseAttributes.Intelligence + level / cutoff;
        curAtts.Faith = baseAttributes.Faith + level / cutoff;
        curAtts.Endurance = baseAttributes.Endurance + level / cutoff;
        curAtts.Willpower = baseAttributes.Willpower + level / cutoff;
        curAtts.Constitution = baseAttributes.Constitution + level / cutoff;
        curAtts.Luck = baseAttributes.Luck + level / cutoff;

        return curAtts;
    }
}