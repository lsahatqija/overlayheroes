using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class LevelUtils
{
    public static ActorStats LevelActorStats(ActorStats baseStats, Attributes curAttributes, int level)
    {
        ActorStats curStats = new ActorStats();
        Attributes heroAttributes = new Attributes()
        {
            Vitality = curAttributes.Vitality - 1,
            Strength = curAttributes.Strength - 1,
            Dexterity = curAttributes.Dexterity - 1,
            Intelligence = curAttributes.Intelligence - 1,
            Faith = curAttributes.Faith - 1,
            Endurance = curAttributes.Endurance - 1,
            Willpower = curAttributes.Willpower - 1,
            Constitution = curAttributes.Constitution - 1,
            Luck = curAttributes.Luck - 1
        };

        curStats.s_MaximumHealth = baseStats.s_MaximumHealth + 2.5f * heroAttributes.Vitality + 1.5f * level;
        curStats.s_HealthRegeneration = baseStats.s_HealthRegeneration + .1f * heroAttributes.Vitality + 0.1f * heroAttributes.Willpower;

        curStats.s_AttackDamage = baseStats.s_AttackDamage + .1f * heroAttributes.Strength + .01f * level;
        curStats.s_AttackSpeed = baseStats.s_AttackSpeed + .1f * heroAttributes.Dexterity;
        curStats.s_CriticalChance = baseStats.s_CriticalChance + .01f * heroAttributes.Intelligence + .02f * heroAttributes.Luck;
        curStats.s_CriticalDamageMultiplier = baseStats.s_CriticalDamageMultiplier + .1f * heroAttributes.Faith;

        curStats.s_ArcaneEfficiency = baseStats.s_ArcaneEfficiency + .1f * heroAttributes.Intelligence;

        curStats.s_DodgeChance = Mathf.Clamp(baseStats.s_DodgeChance + .01f * heroAttributes.Dexterity + .02f * heroAttributes.Luck, 0f, .8f);    // dodge chance capped at 80%

        curStats.s_MiracleEfficiency = baseStats.s_MiracleEfficiency + .1f * heroAttributes.Faith;

        curStats.s_MaximumStamina = baseStats.s_MaximumStamina + 1.5f * heroAttributes.Endurance;
        curStats.s_StaminaRegeneration = baseStats.s_StaminaRegeneration + .1f * heroAttributes.Endurance + 0.1f * heroAttributes.Constitution;

        curStats.s_AlchemyEfficiency = baseStats.s_AlchemyEfficiency + .05f * heroAttributes.Willpower;

        curStats.s_PhysicalResistance = baseStats.s_PhysicalResistance + 1f * heroAttributes.Willpower + .25f * heroAttributes.Strength;     // divide incoming physical damage by this
        curStats.s_ArcaneResistance = baseStats.s_ArcaneResistance + 1f * heroAttributes.Willpower + .25f * heroAttributes.Intelligence;        // divide incoming magical damage by this
        curStats.s_MiracleResistance = baseStats.s_MiracleResistance + 1f * heroAttributes.Willpower + .25f * heroAttributes.Faith;         // divide incoming holy damage by this

        curStats.s_ResistanceCurse = baseStats.s_ResistanceCurse + 0.5f * heroAttributes.Intelligence + 1.5f * heroAttributes.Constitution;
        curStats.s_ResistanceBleed = baseStats.s_ResistanceBleed + 0.5f * heroAttributes.Faith + 1.5f * heroAttributes.Constitution;
        curStats.s_ResistancePoison = baseStats.s_ResistancePoison + 0.5f * heroAttributes.Strength + 1.5f * heroAttributes.Constitution;
        curStats.s_ResistanceFreeze = baseStats.s_ResistanceFreeze + 0.5f * heroAttributes.Dexterity + 1.5f * heroAttributes.Constitution;

        curStats.s_ItemDropChance = baseStats.s_ItemDropChance + .25f * heroAttributes.Luck;

        return curStats;
    }

    public static Attributes LevelAttributes(Attributes baseAttributes, int level, AttributeList primary, AttributeList secondary, AttributeList tertiary)
    {
        Attributes curAtts = new Attributes()
        {
            Vitality = baseAttributes.Vitality,
            Strength = baseAttributes.Strength,
            Dexterity = baseAttributes.Dexterity,
            Intelligence = baseAttributes.Intelligence,
            Faith = baseAttributes.Faith,
            Endurance = baseAttributes.Endurance,
            Willpower = baseAttributes.Willpower,
            Constitution = baseAttributes.Constitution,
            Luck = baseAttributes.Luck
        };

        // increase primary every level
        switch (primary)
        {
            case AttributeList.Vitality:
                curAtts.Vitality += level;
                break;
            case AttributeList.Strength:
                curAtts.Strength += level;
                break;
            case AttributeList.Dexterity:
                curAtts.Dexterity += level;
                break;
            case AttributeList.Intelligence:
                curAtts.Intelligence += level;
                break;
            case AttributeList.Faith:
                curAtts.Faith += level;
                break;
            case AttributeList.Endurance:
                curAtts.Endurance += level;
                break;
            case AttributeList.Willpower:
                curAtts.Willpower += level;
                break;
            case AttributeList.Constitution:
                curAtts.Constitution += level;
                break;
            case AttributeList.Luck:
                curAtts.Luck += level;
                break;
        }

        // increase secondary every 2nd level
        int secondaryIncreases = level / 2 + level % 2;
        switch (secondary)
        {
            case AttributeList.Vitality:
                curAtts.Vitality += secondaryIncreases;
                break;
            case AttributeList.Strength:
                curAtts.Strength += secondaryIncreases;
                break;
            case AttributeList.Dexterity:
                curAtts.Dexterity += secondaryIncreases;
                break;
            case AttributeList.Intelligence:
                curAtts.Intelligence += secondaryIncreases;
                break;
            case AttributeList.Faith:
                curAtts.Faith += secondaryIncreases;
                break;
            case AttributeList.Endurance:
                curAtts.Endurance += secondaryIncreases;
                break;
            case AttributeList.Willpower:
                curAtts.Willpower += secondaryIncreases;
                break;
            case AttributeList.Constitution:
                curAtts.Constitution += secondaryIncreases;
                break;
            case AttributeList.Luck:
                curAtts.Luck += secondaryIncreases;
                break;
        }


        // increase tertiary every 3rd level
        int tertiaryIncreases = level / 3 + (level % 3 == 2 ? 1 : 0);
        switch (tertiary)
        {
            case AttributeList.Vitality:
                curAtts.Vitality += tertiaryIncreases;
                break;
            case AttributeList.Strength:
                curAtts.Strength += tertiaryIncreases;
                break;
            case AttributeList.Dexterity:
                curAtts.Dexterity += tertiaryIncreases;
                break;
            case AttributeList.Intelligence:
                curAtts.Intelligence += tertiaryIncreases;
                break;
            case AttributeList.Faith:
                curAtts.Faith += tertiaryIncreases;
                break;
            case AttributeList.Endurance:
                curAtts.Endurance += tertiaryIncreases;
                break;
            case AttributeList.Willpower:
                curAtts.Willpower += tertiaryIncreases;
                break;
            case AttributeList.Constitution:
                curAtts.Constitution += tertiaryIncreases;
                break;
            case AttributeList.Luck:
                curAtts.Luck += tertiaryIncreases;
                break;
        }

        // every 10 levels increase all attributes by 1
        curAtts.Vitality += level / 10;
        curAtts.Strength += level / 10;
        curAtts.Dexterity += level / 10;
        curAtts.Intelligence += level / 10;
        curAtts.Faith += level / 10;
        curAtts.Endurance += level / 10;
        curAtts.Willpower += level / 10;
        curAtts.Constitution += level / 10;
        curAtts.Luck += level / 10;

        Logging.Instance.Log($"Final attributes at level {level}: VIT {curAtts.Vitality}, STR {curAtts.Strength}, DEX {curAtts.Dexterity}, INT {curAtts.Intelligence}, FAI {curAtts.Faith}, END {curAtts.Endurance}, WIL {curAtts.Willpower}, CON {curAtts.Constitution}, LCK {curAtts.Luck}");

        return curAtts;
    }

    public static Attributes LevelAttributesGeneric(Attributes baseAttributes, int level)
    {
        Attributes curAtts = new Attributes()
        {
            Vitality = baseAttributes.Vitality,
            Strength = baseAttributes.Strength,
            Dexterity = baseAttributes.Dexterity,
            Intelligence = baseAttributes.Intelligence,
            Faith = baseAttributes.Faith,
            Endurance = baseAttributes.Endurance,
            Willpower = baseAttributes.Willpower,
            Constitution = baseAttributes.Constitution,
            Luck = baseAttributes.Luck
        };

        // every 5 levels increase all attributes by 1
        int cutoff = 5;
        curAtts.Vitality += level / cutoff;
        curAtts.Strength += level / cutoff;
        curAtts.Dexterity += level / cutoff;
        curAtts.Intelligence += level / cutoff;
        curAtts.Faith += level / cutoff;
        curAtts.Endurance += level / cutoff;
        curAtts.Willpower += level / cutoff;
        curAtts.Constitution += level / cutoff;
        curAtts.Luck += level / cutoff;

        return curAtts;
    }
}
}
