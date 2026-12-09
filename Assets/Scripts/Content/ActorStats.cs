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
    public float s_AttackSpeed = 1f;
    public float s_CriticalChance;
    public float s_CriticalDamageMultiplier;
    public float s_DodgeChance;
    public float s_ArcaneEfficiency = 1f;
    public float s_HolyPower = 1f;
    public float s_MiracleEfficiency;
    public float s_AlchemyEfficiency;
    [Min(0f)] public float s_PhysicalResistance;
    [Min(0f)] public float s_ArcaneResistance;
    [Min(0f)] public float s_MiracleResistance;
    [Min(0f)] public float s_ResistanceCurse;
    [Min(0f)] public float s_ResistanceFreeze;
    [Min(0f)] public float s_ResistancePoison;
    [Min(0f)] public float s_ResistanceBleed;
    [Min(0f)] public float s_ItemDropChance;
}
}
