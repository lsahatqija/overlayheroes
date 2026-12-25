using System.Collections.Generic;
using OverlayHeroes.Progression;
using Sisus.Init;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    [Service]
    public class LevelManager : MonoBehaviour<GameSettings>
    {
        CampaignProgression progression;
        Dictionary<LevelSO, (List<EnemyWave> Ordinary, EnemyWave Boss)> preparedWaves;
        List<(ZoneSO Zone, List<LevelSO> Levels)> runtimeZones;
        readonly HashSet<EnemyWave> failedWaves = new HashSet<EnemyWave>();
        const int OrdinaryWavesPerChaosBoss = 4;
        readonly List<(int Zone, int Level, EnemyWave Wave)> chaosOrdinary = new();
        readonly List<(int Zone, int Level, EnemyWave Wave)> chaosBosses = new();
        readonly (int Zone, int Level, EnemyWave Wave)[] chaosBlock = new (int, int, EnemyWave)[OrdinaryWavesPerChaosBoss];
        List<(int Zone, int Level, EnemyWave Wave)> chaosBossDeck;
        long chaosDeckCycle = -1;
        int chaosBlockIndex = -1;
        int chaosSeed;

        public List<ZoneSO> zones { get; private set; } = new List<ZoneSO>();
        public int currentZone => chaosSeed != 0 ? ChaosWave(progression.Encounter).Zone : progression?.Encounter.Zone ?? 0;
        public int currentLevelInZone => chaosSeed != 0 ? ChaosWave(progression.Encounter).Level : progression?.Encounter.Level ?? 0;
        public int maxWavesInLevel => chaosSeed != 0 ? OrdinaryWavesPerChaosBoss : OrdinaryWaveCount(CurrentLevel);
        public int curWaveInLevel => progression?.Encounter.Wave ?? 0;
        public bool inBossWave => progression?.Encounter.Phase == EncounterPhase.BossWave;
        public long NewGamePlusCycle => progression?.Campaign.Cycle ?? 0;

        protected override void Init(GameSettings gameSettings) { }

        public bool TryInitializeLevelManager(IReadOnlyList<ZoneSO> catalogZones, int enemyCapacity, int startingZone = 0)
        {
            if (!EncounterContent.TryPrepare(catalogZones, enemyCapacity, ReportContentIssue, out var waves, out var filteredZones))
                return false;
            if (startingZone < 0 || startingZone >= filteredZones.Count)
            {
                ReportContentIssue(null, true, $"Starting zone index {startingZone} is outside the runtime catalog.");
                return false;
            }

            filteredZones.Sort((a, b) => a.Zone.ZoneOrder.CompareTo(b.Zone.ZoneOrder));
            runtimeZones = filteredZones;
            zones = filteredZones.ConvertAll(entry => entry.Zone);
            preparedWaves = waves;
            chaosSeed = 0;
            chaosDeckCycle = -1;
            PrepareChaosPools();
            failedWaves.Clear();
            progression = new CampaignProgression(BuildDefinition(),
                encounter: new EncounterState(startingZone, phase: OrdinaryWaveCount(runtimeZones[startingZone].Levels[0]) == 0
                    ? EncounterPhase.BossWave : EncounterPhase.OrdinaryWave), hasBoss: HasBoss);
            return true;
        }

        static void ReportContentIssue(Object asset, bool error, string message)
        {
            string diagnostic = $"{(asset != null ? asset.name : nameof(RuntimeContentCatalog))}: {message}";
            if (error)
                Debug.LogError(diagnostic, asset);
            else
                Debug.LogWarning(diagnostic, asset);
        }

        IReadOnlyList<IReadOnlyList<int>> BuildDefinition()
        {
            if (chaosSeed != 0)
            {
                var waves = new int[chaosBosses.Count];
                System.Array.Fill(waves, OrdinaryWavesPerChaosBoss);
                return new[] { waves };
            }

            var definition = new List<IReadOnlyList<int>>(zones.Count);
            foreach (var zone in runtimeZones)
            {
                var levels = new List<int>(zone.Levels.Count);
                foreach (LevelSO level in zone.Levels)
                    levels.Add(OrdinaryWaveCount(level));
                definition.Add(levels);
            }
            return definition;
        }

        int OrdinaryWaveCount(LevelSO level) => preparedWaves[level].Ordinary.Count == 0 ? 0 : level.preBossWaveCount;

        bool HasBoss(int zone, int level) => chaosSeed != 0 || preparedWaves[runtimeZones[zone].Levels[level]].Boss != null;

        public EnemyWave InitializeLevel() => chaosSeed != 0 ? GetCurrentWave() : OrdinaryWaveCount(CurrentLevel) > 0
            ? preparedWaves[CurrentLevel].Ordinary[0] : preparedWaves[CurrentLevel].Boss;
        internal ProgressionResult CompleteEncounter() => progression.CompleteEncounter();

        internal CampaignSaveDto CaptureCampaignCheckpoint()
        {
            CampaignSaveDto save = CampaignSaveData.CaptureProgression(progression);
            save.chaosSeed = chaosSeed;
            save.chaosUsesBossDeck = chaosSeed != 0;
            return save;
        }

        internal bool SupportsChaos => chaosOrdinary.Count > 0 && chaosBosses.Count > 0;
        internal void RestartCampaign(bool chaos = false)
        {
            chaosSeed = chaos ? Random.Range(1, int.MaxValue) : 0;
            SetCampaign(new CampaignProgression(BuildDefinition(), hasBoss: HasBoss));
        }

        internal CampaignProgression ReadCampaign(CampaignSaveDto save)
        {
            if ((save.chaosSeed == 0) != (chaosSeed == 0))
                throw new System.ArgumentException("Saved encounter order belongs to a different game mode.", nameof(save));
            if (chaosSeed != 0 && !save.chaosUsesBossDeck)
            {
                CampaignSaveData.ValidateVersion(save);
                int oldGroups = System.Math.Max(chaosBosses.Count,
                    (chaosOrdinary.Count + OrdinaryWavesPerChaosBoss - 1) / OrdinaryWavesPerChaosBoss);
                if (save.cycle < 0 || save.level < 0 || save.level >= oldGroups ||
                    save.cycle > (long.MaxValue - save.level) / oldGroups)
                    throw new System.ArgumentOutOfRangeException(nameof(save), "Saved Chaos block is invalid.");
                long block = save.cycle * oldGroups + save.level;
                save.cycle = block / chaosBosses.Count;
                save.level = (int)(block % chaosBosses.Count);
                save.chaosUsesBossDeck = true;
            }
            return CampaignSaveData.RestoreProgression(BuildDefinition(), save, HasBoss);
        }

        internal void SetCampaign(CampaignProgression campaign, int savedChaosSeed = 0)
        {
            if (savedChaosSeed != 0)
                chaosSeed = savedChaosSeed;
            chaosDeckCycle = -1;
            progression = campaign;
            failedWaves.Clear();
        }

        void PrepareChaosPools()
        {
            chaosOrdinary.Clear();
            chaosBosses.Clear();
            for (int zone = 0; zone < runtimeZones.Count; zone++)
            for (int level = 0; level < runtimeZones[zone].Levels.Count; level++)
            {
                var waves = preparedWaves[runtimeZones[zone].Levels[level]];
                foreach (EnemyWave wave in waves.Ordinary)
                    chaosOrdinary.Add((zone, level, wave));
                if (waves.Boss != null)
                    chaosBosses.Add((zone, level, waves.Boss));
            }
        }

        System.Random ChaosRandom(long cycle, int block)
        {
            int cycleSeed = unchecked((chaosSeed * 397 ^ (int)cycle) * 397 ^ (int)(cycle >> 32));
            return new System.Random(unchecked(cycleSeed * 397 ^ block));
        }

        (int Zone, int Level, EnemyWave Wave) ChaosBoss(int block)
        {
            long cycle = progression.Campaign.Cycle;
            if (chaosDeckCycle != cycle)
            {
                chaosBossDeck = new List<(int Zone, int Level, EnemyWave Wave)>(chaosBosses);
                Shuffle(chaosBossDeck, ChaosRandom(cycle, -1));
                chaosDeckCycle = cycle;
                chaosBlockIndex = -1;
            }

            return chaosBossDeck[block];
        }

        static void Shuffle<T>(List<T> waves, System.Random random)
        {
            for (int index = waves.Count - 1; index > 0; index--)
            {
                int other = random.Next(index + 1);
                (waves[index], waves[other]) = (waves[other], waves[index]);
            }
        }

        (int Zone, int Level, EnemyWave Wave) ChaosWave(EncounterState position)
        {
            var boss = ChaosBoss(position.Level);
            if (chaosBlockIndex != position.Level)
            {
                var random = ChaosRandom(chaosDeckCycle, position.Level);
                for (int wave = 0; wave < chaosBlock.Length; wave++)
                    chaosBlock[wave] = chaosOrdinary[random.Next(chaosOrdinary.Count)];
                chaosBlockIndex = position.Level;
            }

            return position.Phase == EncounterPhase.BossWave ? boss : chaosBlock[position.Wave];
        }

        internal ProgressionResult SkipFailedWave(EnemyWave wave)
        {
            if (wave != null)
                failedWaves.Add(wave);
            return progression.SkipEncounter();
        }

        public EnemyWave GetCurrentWave()
        {
            if (chaosSeed != 0)
            {
                EnemyWave wave = ChaosWave(progression.Encounter).Wave;
                return failedWaves.Contains(wave) ? null : wave;
            }

            var waves = preparedWaves[CurrentLevel];
            if (inBossWave)
                return failedWaves.Contains(waves.Boss) ? null : waves.Boss;
            if (failedWaves.Count != 0)
            {
                if (curWaveInLevel == 0 && !failedWaves.Contains(waves.Ordinary[0]))
                    return waves.Ordinary[0];
                var candidates = new List<EnemyWave>();
                for (int i = 1; i < waves.Ordinary.Count; i++)
                    if (!failedWaves.Contains(waves.Ordinary[i]))
                        candidates.Add(waves.Ordinary[i]);
                if (candidates.Count > 0)
                    return candidates[Random.Range(0, candidates.Count)];
                return failedWaves.Contains(waves.Ordinary[0]) ? null : waves.Ordinary[0];
            }
            if (curWaveInLevel == 0 || waves.Ordinary.Count == 1)
                return waves.Ordinary[0];
            return waves.Ordinary[Random.Range(1, waves.Ordinary.Count)];
        }

        public void ResetToCheckpoint()
        {
            failedWaves.Clear();
            progression.ResetEncounterToZoneCheckpoint();
        }
        public int GetLevelsCompleted() => progression.Campaign.CompletedLevels >= int.MaxValue
            ? int.MaxValue : (int)progression.Campaign.CompletedLevels;
        public ZoneSO GetCurrentZone() => zones[currentZone];
        internal ZoneSO CurrentCampaignZone => chaosSeed == 0 ? GetCurrentZone() : null;
        public LevelSO GetCurrentLevel() => CurrentLevel;

        internal string GetLevelSaveKey(LevelSO level)
        {
            if (level == null) return null;
            foreach (var entry in runtimeZones)
                if (entry.Levels.Contains(level)) return LevelSaveKey(entry.Zone, level);
            return null;
        }

        internal LevelSO FindSavedLevel(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            foreach (var entry in runtimeZones)
                foreach (LevelSO level in entry.Levels)
                    if (LevelSaveKey(entry.Zone, level) == key) return level;
            return null;
        }

        static string LevelSaveKey(ZoneSO zone, LevelSO level) => string.IsNullOrEmpty(level.LevelId)
            ? $"asset:{zone.name}/{level.name}" : $"id:{level.LevelId}";
        internal string CurrentZoneName => chaosSeed == 0 ? GetCurrentZone().ZoneName
            : $"[Chaos Zone {(ulong)progression.Campaign.Cycle + 1}]";
        internal string CurrentLevelName
        {
            get
            {
                if (chaosSeed == 0)
                    return CurrentLevel.LevelName;
                var boss = ChaosBoss(progression.Encounter.Level);
                return runtimeZones[boss.Zone].Levels[boss.Level].LevelName;
            }
        }

        public Vector2 GetLevelProgression() => progression == null ? Vector2.zero : new Vector2(curWaveInLevel, maxWavesInLevel);
        public Vector2 GetZoneProgression() => progression == null ? Vector2.zero : chaosSeed != 0
            ? new Vector2(progression.Encounter.Level, chaosBosses.Count)
            : new Vector2(currentLevelInZone, runtimeZones[currentZone].Levels.Count);
        public Vector2 GetGameProgression() => new Vector2(currentZone, zones.Count);

        internal LevelSO GetLevel(EncounterState position)
        {
            if (chaosSeed == 0)
                return runtimeZones[position.Zone].Levels[position.Level];
            var source = ChaosWave(position);
            return runtimeZones[source.Zone].Levels[source.Level];
        }

        LevelSO CurrentLevel => GetLevel(progression.Encounter);
    }
}
