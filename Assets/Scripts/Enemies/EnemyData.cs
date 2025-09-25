using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Enemy Data", order = 0)]
public class EnemyData : ScriptableObject
{
    public string EnemyClass;
    public EnemyType EnemyType;
    public ActorStats baseStats;
    public Attributes enemyAttributes;
    public List<Ability> abilities; // Drag abilities here in Unity Inspector
    public int experienceReward;

    [Tooltip("The enemy's position preference in the team. 1 is the most forward position, 5 is the most back position.")]
    [Range(1, 5)] public int positionPreference;

    public Sprite EnemyPortrait;
}

public enum EnemyType
{
    Minion,
    Major,
    Elite,
    Boss
}