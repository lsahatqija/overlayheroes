using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "New Enemy Data", order = 0)]
public class EnemyData : ScriptableObject
{
    public string EnemyClass;
    [Tooltip("Transparent uses the Encounter Log text color.")]
    public Color logColor = Color.clear;
    public EnemyRank EnemyType;
    public ActorStats baseStats;
    public Attributes enemyAttributes;
    [Tooltip("Final attributes at level 100. The gains must total 99 points.")]
    public Attributes idealAllocation;
    public List<Ability> abilities; // Drag abilities here in Unity Inspector
    [FormerlySerializedAs("experienceReward")]
    public int essenceReward;

    [Tooltip("The enemy's position preference in the team. 1 is the most forward position, 5 is the most back position.")]
    [Range(1, 5)] public int positionPreference;

    public Sprite EnemyPortrait;
    [Tooltip("Full-page detail art. Falls back to the enemy's current idle sprite when empty.")]
    public Sprite DetailArt;


    public List<EnemyTags> enemyTags; // e.g., Undead, Demon, Beast, etc.
}

public enum EnemyRank
{
    Minion,
    Major,
    Elite,
    Boss
}

[Serializable]
public enum EnemyTags
{
    Undead,
    Ghost,
    Beast,
    Humanoid,
    Knight,
    Plant,
    Construct,
    Dragon,
    Demon,
    Angel,
    Horror,
    Psychic
}
}
