using System;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[Serializable]
public class Attributes
{
    internal Attributes Copy() => (Attributes)MemberwiseClone();

    [Range(1, 1000)] public int Vitality = 1;
    [Range(1, 1000)] public int Strength = 1;
    [Range(1, 1000)] public int Dexterity = 1;
    [Range(1, 1000)] public int Intelligence = 1;
    [Range(1, 1000)] public int Faith = 1;
    [Range(1, 1000)] public int Endurance = 1;
    [Range(1, 1000)] public int Willpower = 1;
    [Range(1, 1000)] public int Constitution = 1;
    [Range(1, 1000)] public int Luck = 1;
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
}
