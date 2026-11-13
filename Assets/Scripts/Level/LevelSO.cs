using System;
using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Level", menuName = "ScriptableObjects/LevelSO", order = 1)]
public class LevelSO : ScriptableObject
{
    public string LevelName;
    public List<EnemyWave> Waves;
    public int preBossWaveCount;
    public EnemyWave bossWave;

    public Dialogue BossIntro;
    public List<Dialogue> HeroIntroReply;
    public Dialogue BossOutro;
}

[Serializable]
public class Dialogue
{
    public string TalkerName;
    public Sprite DialoguePortrait;
    public string DialogueText;
}
}
