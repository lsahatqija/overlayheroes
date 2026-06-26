using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Zone", menuName = "ScriptableObjects/ZoneSO", order = 1)]
public class ZoneSO : ScriptableObject
{
    public int ZoneOrder;
    public string ZoneName;
    public List<LevelSO> levels;
}
