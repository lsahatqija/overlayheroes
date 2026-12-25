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

            EnemyWave PrepareWave(LevelSO level, EnemyWave wave, string label)
            {
                if (wave?.m_Enemies == null || wave.m_Enemies.Count == 0)
                {
                    report(level, false, $"{label} contains no enemies and will be excluded.");
                    return null;
                }

                bool usable = true;
                void Drop(string reason)
                {
                    usable = false;
                    report(level, false, $"{label} will be excluded: {reason}");
                }

                if (wave.m_Enemies.Count > capacity)
                    Drop($"requires {wave.m_Enemies.Count} enemy slots but capacity is {capacity}.");

                for (int i = 0; i < wave.m_Enemies.Count; i++)
                {
                    GameObject prefab = wave.m_Enemies[i];
                    if (prefab == null || !prefab.activeSelf || !prefab.TryGetComponent(out Enemy enemy) || !enemy.enabled)
                        Drop($"enemy {i + 1} ({(prefab != null ? prefab.name : "missing prefab")}) needs an active Enemy component on the prefab root.");
                    else if (enemy.GetEnemyData() == null)
                        Drop($"enemy {i + 1} ({prefab.name}) is missing Enemy data.");
                }

                if (!usable)
                    return null;

                return new EnemyWave
                {
                    IsBossWave = wave.IsBossWave,
                    RewardQuality = wave.RewardQuality,
                    BossUniqueTemplateId = wave.BossUniqueTemplateId,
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
                    report(null, false, $"Zone reference {zoneIndex + 1} is missing and will be excluded.");
                    continue;
                }

                if (zone.Testing)
                    continue;

                if (zone.levels == null || zone.levels.Count == 0)
                {
                    report(zone, false, "Zone contains no levels and will be excluded.");
                    continue;
                }

                var runtimeLevels = new List<LevelSO>(zone.levels.Count);
                for (int levelIndex = 0; levelIndex < zone.levels.Count; levelIndex++)
                {
                    LevelSO level = zone.levels[levelIndex];
                    if (level == null)
                    {
                        report(zone, false, $"Level reference {levelIndex + 1} is missing and will be excluded.");
                        continue;
                    }
                    if (level.Testing)
                        continue;
                    if (levels.ContainsKey(level))
                    {
                        runtimeLevels.Add(level);
                        continue;
                    }

                    var ordinary = new List<EnemyWave>();
                    int waveCount = level.Waves?.Count ?? 0;
                    for (int i = 0; i < waveCount; i++)
                    {
                        EnemyWave wave = PrepareWave(level, level.Waves[i], $"Ordinary wave {i + 1}");
                        if (wave != null)
                            ordinary.Add(wave);
                    }
                    if (ordinary.Count > 0 && level.preBossWaveCount < 1)
                    {
                        report(level, false, "Ordinary waves will be excluded because preBossWaveCount must be at least one.");
                        ordinary.Clear();
                    }

                    EnemyWave boss = PrepareWave(level, level.bossWave, "Boss wave");
                    if (ordinary.Count == 0 && boss == null)
                    {
                        report(level, false, "Level will be excluded because it has no usable ordinary or boss waves.");
                        continue;
                    }

                    levels.Add(level, (ordinary, boss));
                    runtimeLevels.Add(level);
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
