using System;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[Serializable]
public class ActorStats
{
    internal ActorStats Copy() => (ActorStats)MemberwiseClone();

    public float s_MaximumHealth;
    public float s_HealthRegeneration;
    public float s_MaximumStamina;
    public float s_StaminaRegeneration;
    public float s_AttackDamage;
    public float s_AttackSpeed;
    public float s_CriticalChance;
    public float s_CriticalDamageMultiplier;
    public float s_DodgeChance;
    public float s_ArcaneEfficiency;
    public float s_MiracleEfficiency;
    public float s_AlchemyEfficiency;
    [Range(0f, 100f)] public float s_PhysicalResistance;
    [Range(0f, 100f)] public float s_ArcaneResistance;
    [Range(0f, 100f)] public float s_MiracleResistance;
    [Range(0f, 100f)] public float s_ResistanceCurse;
    [Range(0f, 100f)] public float s_ResistanceFreeze;
    [Range(0f, 100f)] public float s_ResistancePoison;
    [Range(0f, 100f)] public float s_ResistanceBleed;
    [Range(0f, 100f)] public float s_ItemDropChance;
}
}
