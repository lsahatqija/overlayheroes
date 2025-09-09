using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

public class LevelManager : MonoBehaviour
{
    #region Singleton
    public static LevelManager Instance;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    #endregion

    [SerializeField] List<ZoneSO> zones;
    int currentZone = 0;
    int currentLevelInZone = 0;
    int maxWavesInLevel = 3;
    int curWaveInLevel = 0;
    bool inBossWave;

    private void Start()
    {
        InitializeLevelManager();
    }

    public void InitializeLevelManager()
    {
        EventBus.Subscribe(GameEvent.GameStarted, InitializeLevel);
    }

    public void InitializeLevel(object parameter)
    {
        // TODO load saved zone and level progress

        EnemyWave enemyWave = zones[currentZone].levels[currentLevelInZone].Waves[0];

        EnemyManager.Instance.InitializeLevel(enemyWave);
        maxWavesInLevel = zones[currentZone].levels[currentLevelInZone].preBossWaveCount;
        curWaveInLevel = 0;
        inBossWave = false;

        EventBus.Subscribe(GameEvent.EnemyPartyWiped, (obj) => ProgressLevel());
    }

    public void ProgressLevel()
    {        
        curWaveInLevel++;

        if (curWaveInLevel >= maxWavesInLevel)
        {
            if (!inBossWave)
            {
                inBossWave = true;
                CommenceBoss();
                return;
            }
            else
                inBossWave = false;
            
            Logging.Instance.Log($"Level {currentLevelInZone} from {zones[currentZone].ZoneName} completed completed!", LoggingLevel.Info);
            currentLevelInZone++;
            curWaveInLevel = 0;
            maxWavesInLevel = zones[currentZone].levels[currentLevelInZone].preBossWaveCount;
            if (currentLevelInZone >= zones[currentZone].levels.Count)
            {
                Logging.Instance.Log($"{zones[currentZone].ZoneName} Zone completed", LoggingLevel.Info);
                ProgressZone();
                return;   
            }
        }
       
        // we pick a random wave from the list, excluding the first wave
        // this lets us use a small number of defined waves for longer levels
        int randomWave = Random.Range(1, zones[currentZone].levels[currentLevelInZone].Waves.Count);
        EnemyWave enemyWave = zones[currentZone].levels[currentLevelInZone].Waves[randomWave];
        EnemyManager.Instance.InitializeLevel(enemyWave);
    }

    void ProgressZone()
    {
        currentZone++;
        currentLevelInZone = 0;
        inBossWave = false;

        if (currentZone >= zones.Count)
        {
            // TODO handle end of game
            Logging.Instance.Log("All zones completed!");

            //repeat 
            currentLevelInZone = 0;
            currentZone = 0;
            curWaveInLevel = 0;
        }

        EnemyWave enemyWave = zones[currentZone].levels[currentLevelInZone].Waves[0];
        EnemyManager.Instance.InitializeLevel(enemyWave);
    }

    void CommenceBoss()
    {
        EnemyWave enemyWave = zones[currentZone].levels[currentLevelInZone].bossWave;
        EnemyManager.Instance.InitializeLevel(enemyWave);
    }

    public int GetTotalCurrentLevel()
    {
        int totalLevel = 1;

        for (int i = 0; i < zones.Count; i++)
        {
            if (i < currentZone)
            {
                totalLevel += zones[i].levels.Count;
            }
            else if (i == currentZone)
            {
                totalLevel += currentLevelInZone;
            }
        }

        return totalLevel;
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

    public bool IsInBossWave()
    {
        return inBossWave;
    }
}
