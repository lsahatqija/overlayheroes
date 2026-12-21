using System;
using System.Collections.Generic;

namespace OverlayHeroes.Progression
{
    public enum EncounterPhase { OrdinaryWave, BossWave }
    public enum ProgressionStep { OrdinaryWave, BossWave, LevelCompleted, ZoneCompleted, CycleCompleted }

    public sealed class CampaignState
    {
        public long Cycle { get; internal set; }
        public long CompletedWaves { get; internal set; }
        public long CompletedLevels { get; internal set; }
        public long CompletedZones { get; internal set; }
    }

    public sealed class EncounterState
    {
        public EncounterState(int zone = 0, int level = 0, int wave = 0,
            EncounterPhase phase = EncounterPhase.OrdinaryWave)
        {
            Zone = zone;
            Level = level;
            Wave = wave;
            Phase = phase;
        }

        public int Zone { get; }
        public int Level { get; }
        public int Wave { get; }
        public EncounterPhase Phase { get; }
    }

    public readonly struct ProgressionResult
    {
        public ProgressionResult(ProgressionStep step, EncounterState completedEncounter, EncounterState nextEncounter)
        {
            Step = step;
            CompletedEncounter = completedEncounter;
            NextEncounter = nextEncounter;
        }

        public ProgressionStep Step { get; }
        public EncounterState CompletedEncounter { get; }
        public EncounterState NextEncounter { get; }
    }

    public sealed class CampaignProgression
    {
        private readonly IReadOnlyList<IReadOnlyList<int>> ordinaryWaves;
        private readonly Func<int, int, bool> hasBoss;

        public CampaignProgression(IReadOnlyList<IReadOnlyList<int>> ordinaryWaves,
            CampaignState campaign = null, EncounterState encounter = null, Func<int, int, bool> hasBoss = null)
        {
            if (ordinaryWaves == null || ordinaryWaves.Count == 0)
                throw new ArgumentException("At least one zone is required.", nameof(ordinaryWaves));
            this.hasBoss = hasBoss ?? ((_, _) => true);
            for (int zone = 0; zone < ordinaryWaves.Count; zone++)
            {
                if (ordinaryWaves[zone] == null || ordinaryWaves[zone].Count == 0)
                    throw new ArgumentException("Every zone requires at least one level.", nameof(ordinaryWaves));
                for (int level = 0; level < ordinaryWaves[zone].Count; level++)
                    if (ordinaryWaves[zone][level] < 0 ||
                        (ordinaryWaves[zone][level] == 0 && !this.hasBoss(zone, level)))
                        throw new ArgumentException("Every level requires at least one encounter.", nameof(ordinaryWaves));
            }

            this.ordinaryWaves = ordinaryWaves;
            Campaign = campaign ?? new CampaignState();
            Encounter = encounter ?? FirstEncounter(0, 0);
            ValidateState();
        }

        public CampaignState Campaign { get; }
        public EncounterState Encounter { get; private set; }

        public ProgressionResult CompleteEncounter() => AdvanceEncounter(true);

        public ProgressionResult SkipEncounter() => AdvanceEncounter(false);

        private ProgressionResult AdvanceEncounter(bool completedSuccessfully)
        {
            EncounterState completed = Encounter;
            int zone = completed.Zone;
            int level = completed.Level;
            if (completedSuccessfully)
                Campaign.CompletedWaves = Saturating.Add(Campaign.CompletedWaves, 1);

            if (completed.Phase == EncounterPhase.OrdinaryWave)
            {
                if (completed.Wave + 1 < ordinaryWaves[zone][level])
                    return Advance(ProgressionStep.OrdinaryWave, new EncounterState(zone, level, completed.Wave + 1));

                if (hasBoss(zone, level))
                    return Advance(ProgressionStep.BossWave, new EncounterState(zone, level, completed.Wave, EncounterPhase.BossWave));
            }

            if (completedSuccessfully)
                Campaign.CompletedLevels = Saturating.Add(Campaign.CompletedLevels, 1);
            if (level + 1 < ordinaryWaves[zone].Count)
                return Advance(ProgressionStep.LevelCompleted, FirstEncounter(zone, level + 1));

            if (completedSuccessfully)
                Campaign.CompletedZones = Saturating.Add(Campaign.CompletedZones, 1);
            if (zone + 1 < ordinaryWaves.Count)
                return Advance(ProgressionStep.ZoneCompleted, FirstEncounter(zone + 1, 0));

            Campaign.Cycle = Saturating.Add(Campaign.Cycle, 1);
            return Advance(ProgressionStep.CycleCompleted, FirstEncounter(0, 0));
        }

        public void ResetEncounterToZoneCheckpoint() => Encounter = FirstEncounter(Encounter.Zone, 0);

        private EncounterState FirstEncounter(int zone, int level) => new EncounterState(zone, level, phase:
            ordinaryWaves[zone][level] == 0 ? EncounterPhase.BossWave : EncounterPhase.OrdinaryWave);

        private ProgressionResult Advance(ProgressionStep step, EncounterState next)
        {
            var result = new ProgressionResult(step, Encounter, next);
            Encounter = next;
            return result;
        }

        private void ValidateState()
        {
            if (Campaign.Cycle < 0 || Campaign.CompletedWaves < 0 || Campaign.CompletedLevels < 0 ||
                Campaign.CompletedZones < 0 || Encounter.Zone < 0 ||
                Encounter.Zone >= ordinaryWaves.Count || Encounter.Level < 0 ||
                Encounter.Level >= ordinaryWaves[Encounter.Zone].Count || Encounter.Wave < 0 ||
                (Encounter.Phase == EncounterPhase.BossWave
                    ? !hasBoss(Encounter.Zone, Encounter.Level) || Encounter.Wave >= Math.Max(1, ordinaryWaves[Encounter.Zone][Encounter.Level])
                    : Encounter.Phase != EncounterPhase.OrdinaryWave || Encounter.Wave >= ordinaryWaves[Encounter.Zone][Encounter.Level]))
                throw new ArgumentOutOfRangeException(nameof(Encounter), "Saved progression is outside the campaign definition.");
        }
    }

    public sealed class EssenceWallet
    {
        public EssenceWallet(long balance = 0)
        {
            if (balance < 0) throw new ArgumentOutOfRangeException(nameof(balance));
            Balance = balance;
        }

        public long Balance { get; private set; }
        public void Earn(long amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            Balance = Saturating.Add(Balance, amount);
        }

        public bool TrySpend(long amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (amount > Balance) return false;
            Balance -= amount;
            return true;
        }
    }

    public static class NewGamePlusScaling
    {
        public static long Scale(long baseValue, long cycle, double multiplierPerCycle = 1.25d, long cap = long.MaxValue)
        {
            if (baseValue < 0 || cycle < 0 || multiplierPerCycle < 1d || cap < 0)
                throw new ArgumentOutOfRangeException();
            double scaled = baseValue * Math.Pow(multiplierPerCycle, cycle);
            return double.IsInfinity(scaled) || scaled >= cap ? cap : (long)Math.Round(scaled);
        }
    }

    internal static class Saturating
    {
        public static long Add(long value, long amount) => amount > long.MaxValue - value ? long.MaxValue : value + amount;
    }

    [Serializable]
    public sealed class CampaignSaveDto
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public long cycle;
        public long completedWaves;
        public long completedLevels;
        public long completedZones;
        public int zone;
        public int level;
        public int wave;
        public EncounterPhase phase;
        public long essence;
        public int chaosSeed;
        public bool chaosUsesBossDeck;
    }

    public static class CampaignSaveData
    {
        public static CampaignSaveDto Capture(CampaignProgression progression, EssenceWallet wallet)
        {
            if (progression == null) throw new ArgumentNullException(nameof(progression));
            if (wallet == null) throw new ArgumentNullException(nameof(wallet));
            CampaignSaveDto save = CaptureProgression(progression);
            save.essence = wallet.Balance;
            return save;
        }

        public static CampaignSaveDto CaptureProgression(CampaignProgression progression)
        {
            if (progression == null) throw new ArgumentNullException(nameof(progression));
            return new CampaignSaveDto
            {
                cycle = progression.Campaign.Cycle,
                completedWaves = progression.Campaign.CompletedWaves,
                completedLevels = progression.Campaign.CompletedLevels,
                completedZones = progression.Campaign.CompletedZones,
                zone = progression.Encounter.Zone,
                level = progression.Encounter.Level,
                wave = progression.Encounter.Wave,
                phase = progression.Encounter.Phase
            };
        }

        public static void ValidateVersion(CampaignSaveDto save)
        {
            if (save == null) throw new ArgumentNullException(nameof(save));
            if (save.version != CampaignSaveDto.CurrentVersion)
                throw new NotSupportedException($"Save version {save.version} is not supported.");
        }

        public static CampaignProgression RestoreProgression(IReadOnlyList<IReadOnlyList<int>> ordinaryWaves,
            CampaignSaveDto save, Func<int, int, bool> hasBoss = null)
        {
            ValidateVersion(save);
            if (save.phase != EncounterPhase.OrdinaryWave && save.phase != EncounterPhase.BossWave)
                throw new ArgumentOutOfRangeException(nameof(save), "Saved encounter phase is invalid.");

            return new CampaignProgression(ordinaryWaves,
                new CampaignState
                {
                    Cycle = save.cycle,
                    CompletedWaves = save.completedWaves,
                    CompletedLevels = save.completedLevels,
                    CompletedZones = save.completedZones
                },
                new EncounterState(save.zone, save.level, save.wave, save.phase), hasBoss);
        }
    }
}
