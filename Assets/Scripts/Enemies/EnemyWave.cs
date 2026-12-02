using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

public enum WaveRewardQuality { None, Common, Rare, Boss }

[System.Serializable]
public class EnemyWave
{
    public bool IsBossWave;
    public WaveRewardQuality RewardQuality;
    public List<GameObject> m_Enemies;
    internal string AuthoredLabel { get; set; }
}
}
