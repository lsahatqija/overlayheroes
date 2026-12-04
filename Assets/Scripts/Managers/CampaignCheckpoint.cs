using System;
using OverlayHeroes.Progression;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    internal static class CampaignCheckpoint
    {
        internal const string SaveKey = "campaign";
        private const string PreferenceKey = "overlayheroes.modes." + SaveKey + ".checkpoint";

        internal static void Restore(LevelManager levels, bool enabled)
        {
            if (enabled && PlayerPrefs.HasKey(PreferenceKey))
            {
                try
                {
                    var save = JsonUtility.FromJson<CampaignSaveDto>(PlayerPrefs.GetString(PreferenceKey));
                    levels.RestoreCampaign(save);
                    return;
                }
                catch (Exception exception) when (exception is ArgumentException || exception is NotSupportedException)
                {
                    Debug.LogWarning($"Campaign checkpoint could not be loaded. Starting a fresh campaign. {exception.Message}");
                }
            }

            levels.RestartCampaign();
        }

        internal static void Save(LevelManager levels)
        {
            try
            {
                PlayerPrefs.SetString(PreferenceKey, JsonUtility.ToJson(levels.CaptureCampaignCheckpoint()));
                PlayerPrefs.Save();
            }
            catch (PlayerPrefsException exception)
            {
                Debug.LogWarning($"Campaign checkpoint could not be saved. {exception.Message}");
            }
        }
    }
}
