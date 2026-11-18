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

        public List<ZoneSO> zones { get; private set; } = new List<ZoneSO>();
        public int currentZone => progression?.Encounter.Zone ?? 0;
        public int currentLevelInZone => progression?.Encounter.Level ?? 0;
        public int maxWavesInLevel => CurrentLevel.preBossWaveCount;
        public int curWaveInLevel => progression?.Encounter.Wave ?? 0;
        public bool inBossWave => progression?.Encounter.Phase == EncounterPhase.BossWave;
        public long NewGamePlusCycle => progression?.Campaign.Cycle ?? 0;

        protected override void Init(GameSettings gameSettings) { }

        public void InitializeLevelManager(int startingZone = 0)
        {
            LoadLevelResources();
            progression = new CampaignProgression(BuildDefinition(), encounter: new EncounterState(startingZone));
        }

        void LoadLevelResources()
        {
            zones.Clear();
            if (RuntimeAssets.Catalog != null)
                zones.AddRange(RuntimeAssets.Catalog.zones);
            zones.RemoveAll(zone => zone == null);
            zones.Sort((a, b) => a.ZoneOrder.CompareTo(b.ZoneOrder));
        }

        IReadOnlyList<IReadOnlyList<int>> BuildDefinition()
        {
            var definition = new List<IReadOnlyList<int>>(zones.Count);
            foreach (ZoneSO zone in zones)
            {
                var levels = new List<int>(zone.levels.Count);
                foreach (LevelSO level in zone.levels)
                    levels.Add(level.preBossWaveCount);
                definition.Add(levels);
            }
            return definition;
        }

        public EnemyWave InitializeLevel() => CurrentLevel.Waves[0];
        public ProgressionResult CompleteEncounter() => progression.CompleteEncounter();

        public EnemyWave GetCurrentWave()
        {
            if (inBossWave)
                return CurrentLevel.bossWave;
            if (curWaveInLevel == 0 || CurrentLevel.Waves.Count == 1)
                return CurrentLevel.Waves[0];
            return CurrentLevel.Waves[Random.Range(1, CurrentLevel.Waves.Count)];
        }

        public void ResetToCheckpoint() => progression.ResetEncounterToZoneCheckpoint();
        public int GetLevelsCompleted() => progression.Campaign.CompletedLevels >= int.MaxValue
            ? int.MaxValue : (int)progression.Campaign.CompletedLevels;
        public ZoneSO GetCurrentZone() => zones[currentZone];
        public LevelSO GetCurrentLevel() => CurrentLevel;
        public Vector2 GetLevelProgression() => new Vector2(curWaveInLevel, maxWavesInLevel);
        public Vector2 GetZoneProgression() => new Vector2(currentLevelInZone, zones[currentZone].levels.Count);
        public Vector2 GetGameProgression() => new Vector2(currentZone, zones.Count);

        LevelSO CurrentLevel => zones[currentZone].levels[currentLevelInZone];
    }
}
