using UnityEngine;

[CreateAssetMenu(fileName = "New Hero Data", order = 0)]
public class HeroData : ScriptableObject
{
    public string HeroClass;
    public AttributesTable heroAttributes;
    public AttributeList PrimaryAttribute;
    public AttributeList SecondaryAttribute;
    public AttributeList TertiaryAttribute;
}
