using System;
using UnityEngine;

[Serializable]
public class ActorStats
{
    public float s_MaximumHealth;
    public float s_HealthRegeneration;
    public float s_AttackDamage;
    public float s_AttackSpeed;
    public float s_CriticalChance;
    public float s_CriticalDamageMultiplier;
    public float s_DodgeChance;
    public float s_MagicEfficiency;
    public float s_HealingEfficiency;
    public float s_MaximumStamina;
    public float s_StaminaRegeneration;
    public float s_BuffDuration;
    [Range(.1f, 100f)] public float s_PhysicalDamageResistance;
    [Range(.1f, 100f)] public float s_ArcaneDamageResistance;
    [Range(.1f, 100f)] public float s_HolyDamageResistance;
    [Range(.1f, 100f)] public float s_ResistanceCurse;
    [Range(.1f, 100f)] public float s_ResistanceFreeze;
    [Range(.1f, 100f)] public float s_ResistancePoison;
    [Range(.1f, 100f)] public float s_ResistanceBleed;
    [Range(.1f, 100f)] public float s_ItemDropChance;
}