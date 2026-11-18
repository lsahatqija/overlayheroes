using System;
using UnityEngine;

namespace OverlayHeroes.Platform
{
    public sealed class OverlayLifecycle : MonoBehaviour
    {
        const string LastActiveKey = "overlay.last-active-utc";
        public static event Action<TimeSpan> CatchUp;
        DateTime suspendedUtc;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            Application.runInBackground = true;
            GameObject host = new GameObject(nameof(OverlayLifecycle));
            DontDestroyOnLoad(host);
            host.AddComponent<OverlayLifecycle>();
        }

        void Awake()
        {
            if (PlayerPrefs.HasKey(LastActiveKey)
                && long.TryParse(PlayerPrefs.GetString(LastActiveKey), out long ticks))
                PublishCatchUp(new DateTime(ticks, DateTimeKind.Utc));
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) Resume();
            else Suspend();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Suspend();
            else Resume();
        }

        void OnApplicationQuit() => Persist(DateTime.UtcNow);

        void Suspend()
        {
            suspendedUtc = DateTime.UtcNow;
            Persist(suspendedUtc);
        }

        void Resume()
        {
            if (suspendedUtc != default) PublishCatchUp(suspendedUtc);
            suspendedUtc = default;
        }

        static void PublishCatchUp(DateTime fromUtc)
        {
            TimeSpan elapsed = Runtime.SuspensionCatchUpPolicy.Clamp(fromUtc, DateTime.UtcNow);
            if (elapsed > TimeSpan.Zero) CatchUp?.Invoke(elapsed);
            Persist(DateTime.UtcNow);
        }

        static void Persist(DateTime timestamp)
        {
            PlayerPrefs.SetString(LastActiveKey, timestamp.Ticks.ToString());
            PlayerPrefs.Save();
        }
    }
}
