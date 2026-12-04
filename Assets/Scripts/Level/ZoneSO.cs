using System;
using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "Zone", menuName = "ScriptableObjects/ZoneSO", order = 1)]
public class ZoneSO : ScriptableObject
{
    [Tooltip("Exclude this zone from the production campaign.")]
    public bool Testing;
    public int ZoneOrder;
    public string ZoneName;
    public List<LevelSO> levels;
}
}
