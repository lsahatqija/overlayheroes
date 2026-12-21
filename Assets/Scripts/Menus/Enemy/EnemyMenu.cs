using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Sisus.Init;
using System;
using OverlayHeroes.Core;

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
    VisualElement enemyContent;
    VisualElement logContent;
    EncounterLogView logView;
    bool showingLog;
    Label zoneNameText;
    Label levelNameText;
    VisualElement levelProgressFill;
    VisualElement zoneProgressFill;
    Label levelProgressText;
    Label zoneProgressText;
    IDisposable spawnedSubscription, spawnedProgressSubscription, wipedProgressSubscription, gameStateSubscription;

    protected override void Start()
    {
        base.Start();
        m_root = ToolkitView.Mount(this, "EnemyMenu").Q("root");
        ToolkitView.SetDrawerOpen(m_root.Q("drawer"), m_menuOpen);
        m_root.Q<Button>("toggleButton").clicked += ToggleEnemies;
        m_root.Q<Button>("logToggle").clicked += ToggleLog;
        enemyContent = m_root.Q("enemyContent");
        logContent = m_root.Q("logContent");
        logView = new EncounterLogView(logContent);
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

    void ToggleEnemies()
    {
        if (m_menuOpen && showingLog)
            ShowLog(false);
        else
        {
            if (!m_menuOpen)
                ShowLog(false);
            base.ToggleMenu();
        }
    }

    void ToggleLog()
    {
        if (m_menuOpen && showingLog)
        {
            base.ToggleMenu();
            return;
        }

        ShowLog(true);
        if (!m_menuOpen)
            base.ToggleMenu();
    }

    void ShowLog(bool visible)
    {
        showingLog = visible;
        ToolkitView.SetVisible(enemyContent, !visible);
        ToolkitView.SetVisible(logContent, visible);
        if (visible)
            logView.Refresh();
    }

    void LateUpdate()
    {
        if (m_menuOpen && showingLog)
            logView.Refresh();
    }

    void InitializeMenu()
    {
        spawnedSubscription = RuntimeEvents.EnemyRosterSpawned.Subscribe(OnEnemySpawned);
        spawnedProgressSubscription = RuntimeEvents.EnemyRosterSpawned.Subscribe(_ => UpdateProgress());
        wipedProgressSubscription = RuntimeEvents.EnemyPartyWiped.Subscribe(_ => UpdateProgress());
        gameStateSubscription = RuntimeEvents.GameStateChanged.Subscribe(state =>
        {
            if (state != GameState.Menu)
                return;
            cardHolder.Clear();
            SetLevelName("", "");
            UpdateProgress();
        });

        zoneNameText.text = "";
        levelNameText.text = "";
        UpdateLevelProgress();
        UpdateZoneProgress();
    }

    private void OnDestroy()
    {
        spawnedSubscription?.Dispose();
        spawnedProgressSubscription?.Dispose();
        wipedProgressSubscription?.Dispose();
        gameStateSubscription?.Dispose();
    }

    private void OnEnemySpawned(IReadOnlyList<Enemy> enemies)
    {
        cardHolder.Clear();

        PopulateEnemyCards(enemies);

        SetLevelName(m_LevelManager.CurrentZoneName, m_LevelManager.CurrentLevelName);
    }

    private void UpdateProgress()
    {
        UpdateLevelProgress();
        UpdateZoneProgress();
    }

    private void PopulateEnemyCards(IReadOnlyList<Enemy> enemies)
    {
        foreach (Enemy e in enemies)
        {
            VisualElement card = new VisualElement();
            card.AddToClassList("enemy-card");
            VisualElement portraitFrame = new VisualElement();
            portraitFrame.AddToClassList("list-portrait-frame");
            VisualElement portrait = new VisualElement();
            portrait.AddToClassList("list-portrait");
            ToolkitView.SetSprite(portrait, e.GetEnemyData().EnemyPortrait);
            portraitFrame.Add(portrait);
            card.Add(portraitFrame);
            Label name = new Label(e.GetEnemyData().EnemyName);
            name.AddToClassList("list-name");
            card.Add(name);
            card.RegisterCallback<PointerUpEvent>(_ => RuntimeEvents.EnemyInspect.Publish(e));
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
