using System;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[Serializable]
public class Attributes
{
    internal Attributes Copy() => (Attributes)MemberwiseClone();
    internal static readonly AttributeList[] Kinds =
    {
        AttributeList.Vitality, AttributeList.Strength, AttributeList.Dexterity,
        AttributeList.Intelligence, AttributeList.Faith, AttributeList.Endurance,
        AttributeList.Willpower, AttributeList.Constitution, AttributeList.Luck
    };

    internal int this[AttributeList kind]
    {
        get => kind switch
        {
            AttributeList.Vitality => Vitality, AttributeList.Strength => Strength,
            AttributeList.Dexterity => Dexterity, AttributeList.Intelligence => Intelligence,
            AttributeList.Faith => Faith, AttributeList.Endurance => Endurance,
            AttributeList.Willpower => Willpower, AttributeList.Constitution => Constitution,
            AttributeList.Luck => Luck, _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        set
        {
            switch (kind)
            {
                case AttributeList.Vitality: Vitality = value; break;
                case AttributeList.Strength: Strength = value; break;
                case AttributeList.Dexterity: Dexterity = value; break;
                case AttributeList.Intelligence: Intelligence = value; break;
                case AttributeList.Faith: Faith = value; break;
                case AttributeList.Endurance: Endurance = value; break;
                case AttributeList.Willpower: Willpower = value; break;
                case AttributeList.Constitution: Constitution = value; break;
                case AttributeList.Luck: Luck = value; break;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }

    [Min(1)] public int Vitality = 1;
    [Min(1)] public int Strength = 1;
    [Min(1)] public int Dexterity = 1;
    [Min(1)] public int Intelligence = 1;
    [Min(1)] public int Faith = 1;
    [Min(1)] public int Endurance = 1;
    [Min(1)] public int Willpower = 1;
    [Min(1)] public int Constitution = 1;
    [Min(1)] public int Luck = 1;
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
