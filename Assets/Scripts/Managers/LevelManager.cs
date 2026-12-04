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

        public List<ZoneSO> zones { get; private set; } = new List<ZoneSO>();
        public int currentZone => progression?.Encounter.Zone ?? 0;
        public int currentLevelInZone => progression?.Encounter.Level ?? 0;
        public int maxWavesInLevel => OrdinaryWaveCount(CurrentLevel);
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

        bool HasBoss(int zone, int level) => preparedWaves[runtimeZones[zone].Levels[level]].Boss != null;

        public EnemyWave InitializeLevel() => OrdinaryWaveCount(CurrentLevel) > 0
            ? preparedWaves[CurrentLevel].Ordinary[0] : preparedWaves[CurrentLevel].Boss;
        internal ProgressionResult CompleteEncounter() => progression.CompleteEncounter();

        internal CampaignSaveDto CaptureCampaignCheckpoint() =>
            CampaignSaveData.CaptureProgression(progression);

        internal void RestartCampaign() => SetCampaign(new CampaignProgression(BuildDefinition(), hasBoss: HasBoss));

        internal CampaignProgression ReadCampaign(CampaignSaveDto save) =>
            CampaignSaveData.RestoreProgression(BuildDefinition(), save, HasBoss);

        internal void SetCampaign(CampaignProgression campaign)
        {
            progression = campaign;
            failedWaves.Clear();
        }

        internal ProgressionResult SkipFailedWave(EnemyWave wave)
        {
            if (wave != null)
                failedWaves.Add(wave);
            return progression.SkipEncounter();
        }

        public EnemyWave GetCurrentWave()
        {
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
        public LevelSO GetCurrentLevel() => CurrentLevel;
        public Vector2 GetLevelProgression() => progression == null ? Vector2.zero : new Vector2(curWaveInLevel, maxWavesInLevel);
        public Vector2 GetZoneProgression() => progression == null ? Vector2.zero : new Vector2(currentLevelInZone, runtimeZones[currentZone].Levels.Count);
        public Vector2 GetGameProgression() => new Vector2(currentZone, zones.Count);

        internal LevelSO GetLevel(EncounterState position) => runtimeZones[position.Zone].Levels[position.Level];

        LevelSO CurrentLevel => GetLevel(progression.Encounter);
    }
}
