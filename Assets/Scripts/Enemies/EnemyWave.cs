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
    [Tooltip("Optional item template ID for the guaranteed boss wave Unique reward.")]
    public string BossUniqueTemplateId;
    public List<GameObject> m_Enemies;
    internal string AuthoredLabel { get; set; }
}
}
