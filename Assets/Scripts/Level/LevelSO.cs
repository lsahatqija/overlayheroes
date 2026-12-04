using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Level", menuName = "ScriptableObjects/LevelSO", order = 1)]
public class LevelSO : ScriptableObject
{
    [Tooltip("Exclude this level from the production campaign.")]
    public bool Testing;
    [Tooltip("Stable content identity used by saves and localization, such as zone1.level1.")]
    public string LevelId;
    public string LevelName;
    public List<EnemyWave> Waves;
    public int preBossWaveCount;
    public EnemyWave bossWave;

    [Tooltip("Standalone dialogue assets available in this level. Assets marked Require Level Reference must appear here to be eligible in this level.")]
    public List<DialogueAsset> Conversations = new List<DialogueAsset>();
}

}
