using System;
using UnityEngine;

[Serializable]
public class Attributes
{
    [Range(1, 1000)] public int Vitality;
    [Range(1, 1000)] public int Strength;
    [Range(1, 1000)] public int Dexterity;
    [Range(1, 1000)] public int Intelligence;
    [Range(1, 1000)] public int Faith;
    [Range(1, 1000)] public int Endurance;
    [Range(1, 1000)] public int Willpower;
    [Range(1, 1000)] public int Constitution;
    [Range(1, 1000)] public int Luck;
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