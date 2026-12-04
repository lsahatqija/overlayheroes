using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OverlayHeroes.Runtime
{
    public static class EncounterContent
    {
        public static bool TryPrepare(IReadOnlyList<ZoneSO> zones, int capacity,
            Action<Object, bool, string> report,
            out Dictionary<LevelSO, (List<EnemyWave> Ordinary, EnemyWave Boss)> prepared) =>
            TryPrepare(zones, capacity, report, out prepared, out _);

        internal static bool TryPrepare(IReadOnlyList<ZoneSO> zones, int capacity,
            Action<Object, bool, string> report,
            out Dictionary<LevelSO, (List<EnemyWave> Ordinary, EnemyWave Boss)> prepared,
            out List<(ZoneSO Zone, List<LevelSO> Levels)> runtimeZones)
        {
            var levels = new Dictionary<LevelSO, (List<EnemyWave>, EnemyWave)>();
            prepared = null;
            runtimeZones = new List<(ZoneSO, List<LevelSO>)>();
            bool valid = true;

            void Error(Object asset, string message)
            {
                valid = false;
                report(asset, true, message);
            }

            EnemyWave PrepareWave(LevelSO level, EnemyWave wave, string label, bool required)
            {
                if (wave?.m_Enemies == null || wave.m_Enemies.Count == 0)
                {
                    if (required)
                        Error(level, $"{label} contains no enemies.");
                    else
                        report(level, false, $"{label} contains no enemies and will be excluded.");
                    return null;
                }

                if (wave.m_Enemies.Count > capacity)
                    Error(level, $"{label} requires {wave.m_Enemies.Count} enemy slots but capacity is {capacity}.");

                for (int i = 0; i < wave.m_Enemies.Count; i++)
                {
                    GameObject prefab = wave.m_Enemies[i];
                    if (prefab == null || !prefab.activeSelf || !prefab.TryGetComponent(out Enemy enemy) || !enemy.enabled)
                        Error(level, $"{label}, enemy {i + 1} ({(prefab != null ? prefab.name : "missing prefab")}): expected an active Enemy component on the prefab root.");
                    else if (enemy.GetEnemyData() == null)
                        Error(level, $"{label}, enemy {i + 1} ({prefab.name}): Enemy data is missing.");
                }

                return new EnemyWave
                {
                    IsBossWave = wave.IsBossWave,
                    RewardQuality = wave.RewardQuality,
                    m_Enemies = new List<GameObject>(wave.m_Enemies),
                    AuthoredLabel = label
                };
            }

            if (zones == null || zones.Count == 0)
            {
                Error(null, "The runtime catalog contains no zones.");
                return false;
            }

            for (int zoneIndex = 0; zoneIndex < zones.Count; zoneIndex++)
            {
                ZoneSO zone = zones[zoneIndex];
                if (zone == null)
                {
                    Error(null, $"Zone reference {zoneIndex + 1} is missing.");
                    continue;
                }

                if (zone.Testing)
                    continue;

                if (zone.levels == null || zone.levels.Count == 0)
                {
                    Error(zone, "Zone contains no levels.");
                    continue;
                }

                var runtimeLevels = new List<LevelSO>(zone.levels.Count);
                for (int levelIndex = 0; levelIndex < zone.levels.Count; levelIndex++)
                {
                    LevelSO level = zone.levels[levelIndex];
                    if (level == null)
                    {
                        Error(zone, $"Level reference {levelIndex + 1} is missing.");
                        continue;
                    }
                    if (level.Testing)
                        continue;
                    runtimeLevels.Add(level);
                    if (levels.ContainsKey(level))
                        continue;

                    if (level.preBossWaveCount < 1)
                        Error(level, "preBossWaveCount must be at least one.");

                    var ordinary = new List<EnemyWave>();
                    int waveCount = level.Waves?.Count ?? 0;
                    for (int i = 0; i < waveCount; i++)
                    {
                        EnemyWave wave = PrepareWave(level, level.Waves[i], $"Ordinary wave {i + 1}", false);
                        if (wave != null)
                            ordinary.Add(wave);
                    }
                    if (ordinary.Count == 0)
                        Error(level, "Level contains no usable ordinary waves.");

                    levels.Add(level, (ordinary, PrepareWave(level, level.bossWave, "Boss wave", true)));
                }

                if (runtimeLevels.Count > 0)
                    runtimeZones.Add((zone, runtimeLevels));
            }

            if (valid && runtimeZones.Count == 0)
                Error(null, "The runtime catalog contains no production zones with playable levels.");

            if (valid)
                prepared = levels;
            return valid;
        }
    }
}
