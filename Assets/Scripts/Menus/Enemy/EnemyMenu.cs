using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

public class EnemyMenu : Menu, IInitializable<GameManager, LevelManager>
{
    LevelManager m_LevelManager;
    public void Init(GameManager gameManager, LevelManager levelManager)
    {
        Init(gameManager);
        m_LevelManager = levelManager;
    }
    protected override bool Init(Context context) => InitArgs.TryGet<EnemyMenu, GameManager, LevelManager>(this);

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

        SetLevelName(m_LevelManager.GetCurrentZone().ZoneName, m_LevelManager.GetCurrentLevel().LevelName);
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
        levelProgressSlider.value = m_LevelManager.GetLevelProgression().x / m_LevelManager.GetLevelProgression().y;
    }

    private void UpdateZoneProgress()
    {
        zoneProgressSlider.value = m_LevelManager.GetZoneProgression().x / m_LevelManager.GetZoneProgression().y;
    }
}
}
