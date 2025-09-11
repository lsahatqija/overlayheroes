using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Level", menuName = "ScriptableObjects/LevelSO", order = 1)]
public class LevelSO : ScriptableObject
{
    public string LevelName;
    public List<EnemyWave> Waves;
    public int preBossWaveCount;
    public EnemyWave bossWave;

    public Sprite DialoguePortrait;
    public string DialogueBeforeBoss;
    public string DialogueAfterBoss;
}
