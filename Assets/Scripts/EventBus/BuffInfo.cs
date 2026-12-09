using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class BuffInfo
{
    public Actor Caster;  // The hero or enemy casting the buff
    public Actor Target;  // The recipient of the buff
    public BuffType BuffType;    // "Strength", "Defense", "Regeneration", etc.
    public float Duration;     // Duration of the buff in seconds
    public float Magnitude;    // How strong the buff is

    internal string RefreshGroup { get; }
    internal AbilityTimedModifiers TimedModifiers { get; }
    internal float Strength { get; }

    internal BuffInfo(Actor caster, Actor target, string refreshGroup, AbilityTimedModifiers modifiers, float strength)
    {
        Caster = caster;
        Target = target;
        Duration = modifiers.duration;
        RefreshGroup = refreshGroup;
        TimedModifiers = modifiers;
        Strength = strength;
    }

    public BuffInfo(Actor caster, Actor target, BuffType buffType, float duration, float magnitude)
    {
        Caster = caster;
        Target = target;
        BuffType = buffType;
        Duration = duration;
        Magnitude = magnitude;
    }
}

public enum BuffType
{
    Fortifty,       // increase physical damage resistance
    Fury,           // increase damage dealt and attack speed
    ArcaneSurge,    // increase spell damage and reduce skill cooldown
    DivineBlessing, // persistent healing over time
    ShadowVeil,     // increase dodge chance and crit chance
    Overcharge,     // massively increase next attack damage only
    BloodPact,      // lifesteal
    Wrath,          // increase attack speed and damage, reduced damage resistance
    Aegis,          // grants a shield that absorbs damage
    SpellWard,      // increase magical damage resistance
    Elemental,      // increase elemental damage
    Accursed,       // when aflicted by a status effect, apply that status effect to attacks
}
}
