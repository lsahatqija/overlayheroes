using UnityEngine;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "RecruitList", menuName = "RecruitList", order = 1)]
public class RecruitList : ScriptableObject
{
    [SerializeField] private List<GameObject> heroPrefabs = new List<GameObject>();
    public List<GameObject> HeroPrefabs => heroPrefabs;
    public void AddHeroPrefab(GameObject heroPrefab)
    {
        if (!heroPrefabs.Contains(heroPrefab))
        {
            heroPrefabs.Add(heroPrefab);
        }
    }
    public void RemoveHeroPrefab(GameObject heroPrefab)
    {
        if (heroPrefabs.Contains(heroPrefab))
        {
            heroPrefabs.Remove(heroPrefab);
        }
    }
}
}
