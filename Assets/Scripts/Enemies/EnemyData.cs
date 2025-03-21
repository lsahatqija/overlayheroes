using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Enemy Data", order = 0)]
public class EnemyData : ScriptableObject
{
    public string EnemyClass;
    public EnemyType EnemyType;
    public List<Ability> abilities; // Drag abilities here in Unity Inspector
}

public enum EnemyType
{
    Minion,
    Major,
    Elite,
    Boss
}