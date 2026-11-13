using UnityEngine;
using System.Collections.Generic;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

[Service]
public class LevelManager : MonoBehaviour<GameSettings>
{
    GameSettings m_GameSettings;

    public List<ZoneSO> zones { get; private set; } = new List<ZoneSO>();

    public int currentZone { get; private set; }
    public int currentLevelInZone { get; private set; }
    public int maxWavesInLevel { get; private set; }
    public int curWaveInLevel { get; private set; }
    public bool inBossWave { get; private set; }

    protected override void Init(GameSettings gameSettings)
    {
        this.m_GameSettings = gameSettings;
    }

    public void InitializeLevelManager(int startingZone = 0)
    {
        LoadLevelResources();

        currentZone = startingZone;
        currentLevelInZone = 0;
        maxWavesInLevel = 3;
        curWaveInLevel = 0;
        inBossWave = false;

    }

    void LoadLevelResources()
    {
        ZoneSO[] loadedZones = Resources.LoadAll<ZoneSO>("Levels/Zones");
        foreach (ZoneSO zone in loadedZones)
        {
            if (zone != null)
            {
                zones.Add(zone);
            }
        }

        zones.Sort((a, b) => a.ZoneOrder.CompareTo(b.ZoneOrder));
    }

    public EnemyWave InitializeLevel()
    {
        EnemyWave enemyWave = zones[currentZone].levels[currentLevelInZone].Waves[0];

        //enemyManager.InitializeLevel(enemyWave);
        maxWavesInLevel = zones[currentZone].levels[currentLevelInZone].preBossWaveCount;
        curWaveInLevel = 0;
        inBossWave = false;

        //EventBus.Subscribe(GameEvent.EnemyPartyWiped, (obj) => ProgressLevel());

        return enemyWave;
    }

    public EnemyWave ProgressLevel()
    {        
        curWaveInLevel++;

        if (curWaveInLevel >= maxWavesInLevel)
        {
            if (!inBossWave)
            {
                inBossWave = true;
                //CommenceBoss();
                EventBus.Publish(GameEvent.BossSpawned, zones[currentZone].levels[currentLevelInZone]);
                return zones[currentZone].levels[currentLevelInZone].bossWave;
            }
            else
            {
                inBossWave = false;
                EventBus.Publish(GameEvent.BossDefeated, zones[currentZone].levels[currentLevelInZone]);

            }
            
            Logging.Instance.Log($"Level {currentLevelInZone} from {zones[currentZone].ZoneName} completed completed!", LoggingLevel.Info);
            currentLevelInZone++;
            if (currentLevelInZone >= zones[currentZone].levels.Count)
            {
                Logging.Instance.Log($"{zones[currentZone].ZoneName} Zone completed", LoggingLevel.Info);
                return ProgressZone();
            }
            curWaveInLevel = 0;
            maxWavesInLevel = zones[currentZone].levels[currentLevelInZone].preBossWaveCount;
        }
        else
        {
            EventBus.Publish(GameEvent.WaveCompleted, zones[currentZone].levels[currentLevelInZone]);
        }

        // we pick a random wave from the list, excluding the first wave
        // this lets us use a small number of defined waves for longer levels
        int randomWave = Random.Range(1, zones[currentZone].levels[currentLevelInZone].Waves.Count);
        EnemyWave enemyWave = zones[currentZone].levels[currentLevelInZone].Waves[randomWave];

        //enemyManager.InitializeLevel(enemyWave);
        return enemyWave;
    }

    EnemyWave ProgressZone()
    {
        curWaveInLevel = 0;
        currentLevelInZone = 0;
        currentZone++;
        inBossWave = false;

        if (currentZone >= zones.Count)
        {
            // TODO handle end of game
            Logging.Instance.Log("All zones completed!");

            //repeat 
            currentZone = 0;
        }

        EventBus.Publish(GameEvent.ZoneCompleted, zones[currentZone - 1]);

        return zones[currentZone].levels[currentLevelInZone].Waves[0];
        //enemyManager.InitializeLevel(enemyWave);
    }

    public void ProgressWave()
    {
        curWaveInLevel++;
        curWaveInLevel = Mathf.Clamp(curWaveInLevel, 0, maxWavesInLevel - 1);
    }

    public EnemyWave GetCurrentWave()
    {
        if (inBossWave)
            return zones[currentZone].levels[currentLevelInZone].bossWave;
        else
        {
            int randomWave = Random.Range(1, zones[currentZone].levels[currentLevelInZone].Waves.Count);
            return zones[currentZone].levels[currentLevelInZone].Waves[randomWave];
        }
    }

    public bool IsLastWaveInLevel()
    {
        return curWaveInLevel >= maxWavesInLevel;
    }

    public bool IsLastLevelInZone()
    {
        return currentLevelInZone >= zones[currentZone].levels.Count - 1;
    }

    public bool IsLastZone()
    {
        return currentZone >= zones.Count - 1;
    }

    public void ResetToCheckpoint()
    {
        curWaveInLevel = 0;
        currentLevelInZone = 0;
        inBossWave = false;
    }

    public int GetLevelsCompleted()
    {
        int levelsCompleted = 0;

        for (int i = 0; i < currentZone; i++)
        {
            levelsCompleted += zones[i].levels.Count;
        }
        levelsCompleted += currentLevelInZone;

        return levelsCompleted;
    }

    public ZoneSO GetCurrentZone()
    {
        return zones[currentZone];
    }

    public LevelSO GetCurrentLevel()
    {
        return zones[currentZone].levels[currentLevelInZone];
    }

    public Vector2 GetLevelProgression()
    {
        return new Vector2(curWaveInLevel, maxWavesInLevel);
    }

    public Vector2 GetZoneProgression()
    {
        return new Vector2(currentLevelInZone, zones[currentZone].levels.Count);
    }

    public Vector2 GetGameProgression()
    {
        return new Vector2(currentZone, zones.Count);
    }

    internal void ProgressToNextLevel()
    {
        Logging.Instance.Log($"Level {currentLevelInZone} from {zones[currentZone].ZoneName} completed completed!", LoggingLevel.Info);
        currentLevelInZone++;
        curWaveInLevel = 0;
    }

    internal void ProgressToNextZone()
    {
        Logging.Instance.Log($"Level {currentLevelInZone} from {zones[currentZone].ZoneName} completed completed!", LoggingLevel.Info);
        currentZone++;
        curWaveInLevel = 0;
        currentLevelInZone = 0;
    }
}
}
