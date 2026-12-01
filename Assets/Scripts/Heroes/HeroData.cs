using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "New Hero Data", order = 0)]
public class HeroData : ScriptableObject
{
    public HeroClass HeroClass;
    public string HeroName;
    [Tooltip("Transparent uses the Encounter Log text color.")]
    public Color logColor = Color.clear;
    public string HeroTitle;
    public ActorStats baseStats;
    public Attributes heroAttributes;
    [Tooltip("Final attributes at level 100. The gains must total 99 points.")]
    public Attributes idealAllocation;
    [HideInInspector] public AttributeList PrimaryAttribute;
    [HideInInspector] public AttributeList SecondaryAttribute;
    [HideInInspector] public AttributeList TertiaryAttribute;
    public HeroType HeroType;
    [Min(0)] public int recruitmentEssenceCost;
    public List<Ability> abilities; // Drag abilities here in Unity Inspector

    [Tooltip("The hero's position preference in the team. 1 is the most forward position, 16 is the most back position.")]
    [Range(1, 16)] public int positionPreference;

    public Sprite heroPortrait;
    [Tooltip("Full-page detail art. Falls back to the hero's current idle sprite when empty.")]
    public Sprite detailArt;
    public Sprite heroCard;

    public List<string> spawnQuip;
    public List<string> levelupQuip;
    public List<string> killQuip;
    public List<string> deathQuip;
}

public enum HeroType
{
    Tank,
    Fighter,
    Mage,
    Support
}

public enum  HeroClass
{
    None,
    Battlebard,
    Cleric,
    Herald,
    Knight,
    Ranger,
    Rogue,
    Sorceress,
    Warden
}
}
