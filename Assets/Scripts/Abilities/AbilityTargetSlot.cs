using UnityEngine;

namespace OverlayHeroes.Runtime
{
    public sealed class AbilityTargetSlot : MonoBehaviour
    {
        [field: SerializeField, Range(1, 4)]
        public int AdjacentPosition { get; private set; } = 1;
    }
}
