using System;
using UnityEngine;

namespace OverlayHeroes.Platform
{
    public sealed class PresentationExpiry : MonoBehaviour
    {
        DateTime deadlineUtc;

        public void Schedule(float seconds)
        {
            deadlineUtc = DateTime.UtcNow.AddSeconds(Mathf.Max(0f, seconds));
            OverlayLifecycle.CatchUp += OnCatchUp;
            Invoke(nameof(Expire), Mathf.Max(0f, seconds));
        }

        void OnCatchUp(TimeSpan _) { if (DateTime.UtcNow >= deadlineUtc) Expire(); }
        void Expire() { OverlayLifecycle.CatchUp -= OnCatchUp; if (this != null) Destroy(gameObject); }
        void OnDestroy() => OverlayLifecycle.CatchUp -= OnCatchUp;
    }
}
