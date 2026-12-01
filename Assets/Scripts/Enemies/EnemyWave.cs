using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[System.Serializable]
public class EnemyWave
{
    public bool IsBossWave;
    public List<GameObject> m_Enemies;
    internal string AuthoredLabel { get; set; }
}
}
