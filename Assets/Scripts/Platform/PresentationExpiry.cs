using System;
using UnityEngine;

namespace OverlayHeroes.Platform
{
    public sealed class PresentationExpiry : MonoBehaviour
    {
        DateTime deadlineUtc;
        bool expired;
        internal event Action Completed;

        public void Schedule(float seconds)
        {
            deadlineUtc = DateTime.UtcNow.AddSeconds(Mathf.Max(0f, seconds));
            OverlayLifecycle.CatchUp += OnCatchUp;
            Invoke(nameof(Expire), Mathf.Max(0f, seconds));
        }

        void OnCatchUp(TimeSpan _) { if (DateTime.UtcNow >= deadlineUtc) Expire(); }
        void Expire()
        {
            if (expired)
                return;

            expired = true;
            CancelInvoke(nameof(Expire));
            OverlayLifecycle.CatchUp -= OnCatchUp;
            Destroy(gameObject);
            var completed = Completed;
            Completed = null;
            completed?.Invoke();
        }
        void OnDestroy() => OverlayLifecycle.CatchUp -= OnCatchUp;
    }
}
