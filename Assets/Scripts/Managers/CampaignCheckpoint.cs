using System;
using System.Globalization;
using System.Numerics;
using OverlayHeroes.Progression;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    [Serializable]
    internal sealed class CampaignRunSave
    {
        internal const int CurrentVersion = 1;
        public int version;
        public string dialogueRunId;
        public CampaignSaveDto progression;
        public HeroSave[] heroes;
        public InventorySave inventory;
        public WaveRewardSave waveRewards;
        public string essence;
        public string essenceEarned;
    }

    [Serializable]
    internal sealed class HeroSave
    {
        public HeroClass heroClass;
        public int level;
        public Attributes attributes;
    }

    internal sealed class CampaignCheckpoint
    {
        internal const string SaveKey = "campaign";
        private readonly string preferenceKey;

        internal CampaignCheckpoint(string preferenceKey = "overlayheroes.modes." + SaveKey + ".checkpoint")
        {
            this.preferenceKey = preferenceKey;
        }

        internal bool TryRead(out CampaignRunSave save, out BigInteger essence, out BigInteger essenceEarned)
        {
            save = null;
            essence = essenceEarned = BigInteger.Zero;
            if (!PlayerPrefs.HasKey(preferenceKey))
                return false;

            try
            {
                save = JsonUtility.FromJson<CampaignRunSave>(PlayerPrefs.GetString(preferenceKey));
                return save?.version == CampaignRunSave.CurrentVersion &&
                    save.progression?.version == CampaignSaveDto.CurrentVersion &&
                    save.heroes?.Length > 0 &&
                    BigInteger.TryParse(save.essence, NumberStyles.None, CultureInfo.InvariantCulture, out essence) &&
                    BigInteger.TryParse(save.essenceEarned, NumberStyles.None, CultureInfo.InvariantCulture, out essenceEarned);
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        internal bool Save(CampaignRunSave save)
        {
            string previous = PlayerPrefs.HasKey(preferenceKey) ? PlayerPrefs.GetString(preferenceKey) : null;
            bool staged = false;
            try
            {
                PlayerPrefs.SetString(preferenceKey, JsonUtility.ToJson(save));
                staged = true;
                PlayerPrefs.Save();
                return true;
            }
            catch (PlayerPrefsException exception)
            {
                if (staged)
                {
                    if (previous == null)
                        PlayerPrefs.DeleteKey(preferenceKey);
                    else
                        PlayerPrefs.SetString(preferenceKey, previous);
                }
                Debug.LogWarning($"Campaign checkpoint could not be saved. {exception.Message}");
                return false;
            }
        }
    }
}
