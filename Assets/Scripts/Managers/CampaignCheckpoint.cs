using System;
using System.Globalization;
using System.Numerics;
using OverlayHeroes.Progression;

namespace OverlayHeroes.Runtime
{
    [Serializable]
    internal sealed class CampaignRunSave
    {
        internal const int CurrentVersion = 1;
        public int version;
        public string dialogueRunId;
        public string lastTarotEncounter;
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
        private readonly PlayerSaveFile file;
        private readonly bool chaos;

        internal CampaignCheckpoint(string path = null, bool chaos = false)
            : this(new PlayerSaveFile(path), chaos)
        {
        }

        internal CampaignCheckpoint(PlayerSaveFile file, bool chaos = false)
        {
            this.file = file;
            this.chaos = chaos;
        }

        internal bool TryRead(out CampaignRunSave save, out BigInteger essence, out BigInteger essenceEarned)
        {
            save = null;
            essence = essenceEarned = BigInteger.Zero;
            if (!file.TryRead(out PlayerSave profile))
                return false;

            CampaignRunSave[] slot = chaos ? profile.chaos : profile.adventure;
            if (slot.Length == 0 || !TryValidate(slot[0], out essence, out essenceEarned))
                return false;

            save = slot[0];
            return true;
        }

        internal bool Save(CampaignRunSave save, Action<PlayerSave, CampaignRunSave> settleTarot = null)
        {
            return IsValid(save) && file.TryUpdate(profile =>
            {
                var previous = chaos ? profile.chaos : profile.adventure;
                save.lastTarotEncounter = previous.Length == 0 ? null : previous[0].lastTarotEncounter;
                settleTarot?.Invoke(profile, save);
                if (chaos)
                    profile.chaos = new[] { save };
                else
                    profile.adventure = new[] { save };
            });
        }

        internal static bool IsValid(CampaignRunSave save) => TryValidate(save, out _, out _);

        private static bool TryValidate(CampaignRunSave save, out BigInteger essence, out BigInteger essenceEarned)
        {
            essence = essenceEarned = BigInteger.Zero;
            return save?.version == CampaignRunSave.CurrentVersion &&
                save.progression?.version == CampaignSaveDto.CurrentVersion &&
                save.heroes?.Length > 0 &&
                BigInteger.TryParse(save.essence, NumberStyles.None, CultureInfo.InvariantCulture, out essence) &&
                BigInteger.TryParse(save.essenceEarned, NumberStyles.None, CultureInfo.InvariantCulture, out essenceEarned);
        }
    }
}
