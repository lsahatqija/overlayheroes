using UnityEngine;
using Sisus.Init;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

public class SpawnPositionManager : MonoBehaviour
{
    public List<Transform> spawnSlots;

    internal void SetPosition(float x, float y)
    {
        transform.localPosition = new Vector3(x, y, transform.localPosition.z);
    }

    internal void SetSlotSpacing(float stepX)
    {
        float centerIndex = (spawnSlots.Count - 1) * .5f;
        for (int i = 0; i < spawnSlots.Count; i++)
        {
            Transform slot = spawnSlots[i];
            if (slot == null)
                continue;

            Vector3 position = slot.localPosition;
            position.x = (i - centerIndex) * stepX;
            slot.localPosition = position;
        }
    }
}
}
