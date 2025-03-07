using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Hero Data", order = 0)]
public class HeroData : ScriptableObject
{
    public string HeroClass;
    public AttributesTable heroAttributes;
    public AttributeList PrimaryAttribute;
    public AttributeList SecondaryAttribute;
    public AttributeList TertiaryAttribute;
    public HeroType HeroType;
    public List<Ability> abilities; // Drag abilities here in Unity Inspector
}

public enum HeroType
{
    Tank,
    Fighter,
    Mage,
    Support
}