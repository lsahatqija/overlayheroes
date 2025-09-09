using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EnemyMenu : Menu
{
    [SerializeField] Transform cardHolder;
    [SerializeField] GameObject enemyCardPrefab;
    List<GameObject> spawnedCards = new List<GameObject>();

    [SerializeField] TextMeshProUGUI zoneNameText;
    [SerializeField] TextMeshProUGUI levelNameText;

    [SerializeField] Slider levelProgressSlider;
    [SerializeField] Slider zoneProgressSlider;

    protected override void Start()
    {
        base.Start();
        
        InitializeMenu();
    }

    void InitializeMenu()
    {
        EventBus.Subscribe(GameEvent.EnemyPartySpawned, OnEnemySpawned);
        EventBus.Subscribe(GameEvent.EnemyPartySpawned, (obj) => UpdateLevelProgress());
        EventBus.Subscribe(GameEvent.EnemyPartySpawned, (obj) => UpdateZoneProgress());
        EventBus.Subscribe(GameEvent.EnemyPartyWiped, (obj) => UpdateLevelProgress());
        EventBus.Subscribe(GameEvent.EnemyPartyWiped, (obj) => UpdateZoneProgress());

        zoneNameText.SetText("");
        levelNameText.SetText("");
        UpdateLevelProgress();
        UpdateZoneProgress();
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe(GameEvent.EnemyPartySpawned, OnEnemySpawned);
        EventBus.Unsubscribe(GameEvent.EnemyPartySpawned, (obj) => UpdateLevelProgress());
        EventBus.Unsubscribe(GameEvent.EnemyPartySpawned, (obj) => UpdateZoneProgress());
        EventBus.Unsubscribe(GameEvent.EnemyPartyWiped, (obj) => UpdateLevelProgress());
        EventBus.Unsubscribe(GameEvent.EnemyPartyWiped, (obj) => UpdateZoneProgress());
    }

    private void OnEnemySpawned(object param)
    {
        foreach (GameObject c in spawnedCards)
        {
            Destroy(c);
        }
        spawnedCards = new List<GameObject>();

        List<Enemy> enemies = param as List<Enemy>;
        PopulateEnemyCards(enemies);

        SetLevelName(LevelManager.Instance.GetCurrentZone().ZoneName, LevelManager.Instance.GetCurrentLevel().LevelName);
    }

    private void PopulateEnemyCards(List<Enemy> enemies)
    {
        foreach (Enemy e in enemies)
        {
            GameObject card = Instantiate(enemyCardPrefab, cardHolder);
            card.TryGetComponent(out EnemyCard EC);
            if (EC)
                EC.SetCardValue(e.GetEnemyData().EnemyClass, e.GetEnemyData().EnemyPortrait);
            spawnedCards.Add(card);
        }
    }

    private void SetLevelName(string zoneName, string levelName)
    {
        zoneNameText.SetText(zoneName);
        levelNameText.SetText(levelName);
    }

    private void UpdateLevelProgress()
    {
        levelProgressSlider.value = LevelManager.Instance.GetLevelProgression().x / LevelManager.Instance.GetLevelProgression().y;
    }

    private void UpdateZoneProgress()
    {
        zoneProgressSlider.value = LevelManager.Instance.GetZoneProgression().x / LevelManager.Instance.GetZoneProgression().y;
    }
}
