using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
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

    VisualElement cardHolder;
    Label zoneNameText;
    Label levelNameText;
    VisualElement levelProgressFill;
    VisualElement zoneProgressFill;
    Label levelProgressText;
    Label zoneProgressText;

    protected override void Start()
    {
        base.Start();
        m_root = ToolkitView.Mount(this, "EnemyMenu").Q("root");
        ToolkitView.SetDrawerOpen(m_root.Q("drawer"), m_menuOpen);
        m_root.Q<Button>("toggleButton").clicked += ToggleMenu;
        cardHolder = m_root.Q("enemyCards");
        zoneNameText = m_root.Q<Label>("zoneName");
        levelNameText = m_root.Q<Label>("levelName");
        levelProgressFill = m_root.Q("levelProgressFill");
        zoneProgressFill = m_root.Q("zoneProgressFill");
        levelProgressText = m_root.Q<Label>("levelProgressText");
        zoneProgressText = m_root.Q<Label>("zoneProgressText");
        GameObject detailObject = new GameObject("EnemyDetailView");
        detailObject.transform.SetParent(transform, false);
        detailObject.AddComponent<EnemyDetailMenu>();
        InitializeMenu();
    }

    void InitializeMenu()
    {
        EventBus.Subscribe(GameEvent.EnemyPartySpawned, OnEnemySpawned);
        EventBus.Subscribe(GameEvent.EnemyPartySpawned, UpdateProgress);
        EventBus.Subscribe(GameEvent.EnemyPartyWiped, UpdateProgress);

        zoneNameText.text = "";
        levelNameText.text = "";
        UpdateLevelProgress();
        UpdateZoneProgress();
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe(GameEvent.EnemyPartySpawned, OnEnemySpawned);
        EventBus.Unsubscribe(GameEvent.EnemyPartySpawned, UpdateProgress);
        EventBus.Unsubscribe(GameEvent.EnemyPartyWiped, UpdateProgress);
    }

    private void OnEnemySpawned(object param)
    {
        cardHolder.Clear();

        List<Enemy> enemies = param as List<Enemy>;
        PopulateEnemyCards(enemies);

        SetLevelName(m_LevelManager.GetCurrentZone().ZoneName, m_LevelManager.GetCurrentLevel().LevelName);
    }

    private void UpdateProgress(object _)
    {
        UpdateLevelProgress();
        UpdateZoneProgress();
    }

    private void PopulateEnemyCards(List<Enemy> enemies)
    {
        foreach (Enemy e in enemies)
        {
            VisualElement card = new VisualElement();
            card.AddToClassList("enemy-card");
            VisualElement portrait = new VisualElement();
            portrait.AddToClassList("list-portrait");
            portrait.AddToClassList("portrait-frame");
            ToolkitView.SetSprite(portrait, e.GetEnemyData().EnemyPortrait);
            card.Add(portrait);
            Label name = new Label(e.GetEnemyData().EnemyClass);
            name.AddToClassList("list-name");
            card.Add(name);
            card.RegisterCallback<PointerUpEvent>(_ => EventBus.Publish(GameEvent.EnemyInspect, e));
            cardHolder.Add(card);
        }
    }

    private void SetLevelName(string zoneName, string levelName)
    {
        zoneNameText.text = zoneName;
        levelNameText.text = levelName;
    }

    private void UpdateLevelProgress()
    {
        Vector2 progression = m_LevelManager.GetLevelProgression();
        SetProgress(levelProgressFill, levelProgressText, progression);
    }

    private void UpdateZoneProgress()
    {
        Vector2 progression = m_LevelManager.GetZoneProgression();
        SetProgress(zoneProgressFill, zoneProgressText, progression);
    }

    static void SetProgress(VisualElement fill, Label text, Vector2 progression)
    {
        float percent = progression.y <= 0f ? 0f : Mathf.Clamp01(progression.x / progression.y) * 100f;
        fill.style.width = Length.Percent(percent);
        text.text = $"{progression.x:0} / {progression.y:0}";
    }
}
}
