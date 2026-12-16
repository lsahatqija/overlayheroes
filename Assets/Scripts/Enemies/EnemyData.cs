using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "New Enemy Data", order = 0)]
public class EnemyData : ScriptableObject
{
    public EnemyClass EnemyClass;
    public string EnemyName;
    [Tooltip("Transparent uses the Encounter Log text color.")]
    public Color logColor = Color.clear;
    public EnemyRank EnemyType;
    public ActorStats baseStats = new ActorStats { s_HealthRegenerationMultiplier = 0f };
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

public enum EnemyClass
{
    None = 0,
    TrainingDummy = 1,
    Wraith = 2,
    SkeletonSoldier = 3,
    SkeletonArcher = 4,
    Acolyte = 5,
    RevenantKing = 6,
    Necromancer = 7,
    Lich = 8,
    BoneGolem = 9,
    Ghoul = 10,
    DeathKnight = 11,
    Succubus = 12,
    Possessor = 13,
    Overlord = 14,
    Jailer = 15,
    Wizard = 16,
    Incubus = 17,
    Sorcerer = 18,
    Imp = 19,
    Matron = 20,
    HellKnight = 21,
    FleshHarvester = 22,
    Hellhound = 23,
    SwampWitch = 24,
    PlagueNymph = 25,
    PestilentCroaker = 26,
    HollowcapSentinel = 27,
    FungalFey = 28,
    RottingBehemoth = 29,
    BogZombie = 30,
    Drowner = 31,
    FungalHorror = 32,
    FungalMage = 33,
    FungalThrall = 34,
    PlagueRat = 35,
    SwampHag = 36,
    ZombieBara = 37,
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
