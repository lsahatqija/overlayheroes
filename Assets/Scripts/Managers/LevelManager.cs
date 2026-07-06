using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using Sisus.Init;

public class LevelManager : MonoBehaviour<GameManager, EnemyManager, HeroManager>
{
    [SerializeField] List<ZoneSO> zones = new List<ZoneSO>();
    private GameManager gameManager;
    private EnemyManager enemyManager;
    private HeroManager heroManager;

    public int currentZone { get; private set; }
    public int currentLevelInZone { get; private set; }
    public int maxWavesInLevel { get; private set; }
    public int curWaveInLevel { get; private set; }
    public bool inBossWave { get; private set; }
    public int totalLevelsCompleted { get; private set; }


    protected override void Init(GameManager gameManager, EnemyManager enemyManager, HeroManager heroManager)
    {
        this.gameManager = gameManager;
        this.enemyManager = enemyManager;
        this.heroManager = heroManager;
    }

    private void Start()
    {
        InitializeLevelManager();
    }

    public void InitializeLevelManager()
    {
        LoadLevelResources();

        totalLevelsCompleted = 0;
        currentZone = 0;
        currentLevelInZone = 0;
        maxWavesInLevel = 3;
        curWaveInLevel = 0;
        inBossWave = false;

        EventBus.Subscribe(GameEvent.GameStarted, InitializeLevel);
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

    public void InitializeLevel(object parameter)
    {
        EnemyWave enemyWave = zones[currentZone].levels[currentLevelInZone].Waves[0];

        enemyManager.InitializeLevel(enemyWave);
        maxWavesInLevel = zones[currentZone].levels[currentLevelInZone].preBossWaveCount;
        curWaveInLevel = 0;
        inBossWave = false;

        EventBus.Subscribe(GameEvent.EnemyPartyWiped, (obj) => ProgressLevel());
    }

    public void ProgressLevel()
    {        
        curWaveInLevel++;
        totalLevelsCompleted++;

        if (curWaveInLevel >= maxWavesInLevel)
        {
            if (!inBossWave)
            {
                inBossWave = true;
                CommenceBoss();
                return;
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
                ProgressZone();
                return;
            }
            curWaveInLevel = 0;
            maxWavesInLevel = zones[currentZone].levels[currentLevelInZone].preBossWaveCount;
        }
       
        // we pick a random wave from the list, excluding the first wave
        // this lets us use a small number of defined waves for longer levels
        int randomWave = Random.Range(1, zones[currentZone].levels[currentLevelInZone].Waves.Count);
        EnemyWave enemyWave = zones[currentZone].levels[currentLevelInZone].Waves[randomWave];
        enemyManager.InitializeLevel(enemyWave);
    }

    void ProgressZone()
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

        EnemyWave enemyWave = zones[currentZone].levels[currentLevelInZone].Waves[0];
        enemyManager.InitializeLevel(enemyWave);
    }

    void CommenceBoss()
    {
        EnemyWave enemyWave = zones[currentZone].levels[currentLevelInZone].bossWave;
        enemyManager.InitializeLevel(enemyWave);
        EventBus.Publish(GameEvent.BossSpawned, zones[currentZone].levels[currentLevelInZone]);
    }

    public void ResetToCheckpoint()
    {
        curWaveInLevel = 0;
        currentLevelInZone = 0;
        inBossWave = false;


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

}
