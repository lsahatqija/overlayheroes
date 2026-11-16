using System;
using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Level", menuName = "ScriptableObjects/LevelSO", order = 1)]
public class LevelSO : ScriptableObject
{
    [Tooltip("Stable content identity used by saves and localization, such as zone1.level1.")]
    public string LevelId;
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
    [Tooltip("Stable content identity, such as dialogue.zone1.boss_intro.")]
    public string DialogueId;
    [Tooltip("Stable speaker identity used for selection, such as hero.knight.")]
    public string SpeakerId;
    public string TalkerNameKey;
    public string DialogueTextKey;
    [Tooltip("English fallback. This is display text, never content identity.")]
    public string TalkerName;
    public Sprite DialoguePortrait;
    [TextArea, Tooltip("English fallback. This is display text, never content identity.")]
    public string DialogueText;
}
}
