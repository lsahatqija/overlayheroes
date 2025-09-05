using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class EnemyMenu : Menu
{
    [SerializeField] Transform cardHolder;
    [SerializeField] GameObject enemyCardPrefab;
    List<GameObject> spawnedCards = new List<GameObject>();

    [SerializeField] TextMeshProUGUI zoneNameText;
    [SerializeField] TextMeshProUGUI levelNameText;

    protected override void Start()
    {
        base.Start();
        EventBus.Subscribe(GameEvent.EnemyPartySpawned, OnEnemySpawned);

        zoneNameText.SetText("");
        levelNameText.SetText("");
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe(GameEvent.EnemyPartySpawned, OnEnemySpawned);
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
}