using System;
using UnityEngine;
using UnityEngine.UIElements;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

public class LevelUpButton : MonoBehaviour<EconomyManager, Hero>
{
    static LevelUpButton openMenu;
    EconomyManager m_EconomyManager;
    Hero hero;

    Label levelCost;
    Button button;
    Button menuButton;
    VisualElement root;
    VisualElement actions;
    VisualElement confirmation;
    DismissButton dismissButton;
    Renderer actorRenderer;
    Vector3 anchorOffset;
    IDisposable characterSizeSubscription;
    bool refreshAnchor;
    [SerializeField] float verticalPixelOffset = 0f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        root = ToolkitView.Mount(this, "HeroActions", 11f).Q("root");
        levelCost = root.Q<Label>("levelCost");
        button = root.Q<Button>("levelUp");
        actions = root.Q("actions");
        confirmation = root.Q("dismissConfirmation");
        dismissButton = hero.GetComponentInChildren<DismissButton>(true);
        actorRenderer = hero.GetComponentInChildren<SpriteRenderer>();
        if (actorRenderer == null)
            actorRenderer = hero.GetComponentInChildren<Renderer>();
        menuButton = root.Q<Button>("menuButton");
        menuButton.clicked += ToggleActions;
        VisualElement levelUpControl = root.Q("levelUpControl");
        levelUpControl.RegisterCallback<PointerEnterEvent>(_ =>
        {
            UpdateCostText();
            ToolkitView.SetVisible(levelCost, true);
        });
        levelUpControl.RegisterCallback<PointerLeaveEvent>(_ => ToolkitView.SetVisible(levelCost, false));
        button.clicked += OnButtonClicked;
        root.Q<Button>("inspect").clicked += () => RuntimeEvents.HeroInspect.Publish(hero);
        root.Q<Button>("dismiss").clicked += () => ToolkitView.SetVisible(confirmation, true);
        root.Q<Button>("cancelDismiss").clicked += () => ToolkitView.SetVisible(confirmation, false);
        root.Q<Button>("confirmDismiss").clicked += ConfirmDismiss;
        SetActionsOpen(false);
        RefreshAnchor();
        characterSizeSubscription = RuntimeEvents.CharacterSizeChanged.Subscribe(_ => refreshAnchor = true);

        RefreshUpgradeButton();
    }

    void LateUpdate()
    {
        if (refreshAnchor)
        {
            RefreshAnchor();
            refreshAnchor = false;
        }

        RefreshUpgradeButton();
        ToolkitView.PositionAtWorld(root, hero.transform.position + anchorOffset, new Vector2(-55f, verticalPixelOffset));
        root.EnableInClassList("is-actor-hovered", IsPointerOverActor());
        if (openMenu == this && !IsMenuButtonVisible())
            CloseMenu();
    }

    bool IsMenuButtonVisible() =>
        menuButton.panel != null && menuButton.visible &&
        root.style.display != DisplayStyle.None && root.resolvedStyle.display != DisplayStyle.None &&
        menuButton.resolvedStyle.display != DisplayStyle.None && menuButton.resolvedStyle.opacity > 0f &&
        menuButton.worldBound.Overlaps(menuButton.panel.visualTree.worldBound);

    void RefreshAnchor() => anchorOffset = ToolkitView.ActorTop(hero) - hero.transform.position;

    bool IsPointerOverActor()
    {
        Camera camera = Camera.main;
        if (actorRenderer == null || camera == null) return false;

        Bounds bounds = actorRenderer.bounds;
        Vector3 center = bounds.center;
        Vector3 extents = bounds.extents;
        float minX = float.PositiveInfinity;
        float minY = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float maxY = float.NegativeInfinity;

        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
        for (int z = -1; z <= 1; z += 2)
        {
            Vector3 screen = camera.WorldToScreenPoint(center + Vector3.Scale(extents, new Vector3(x, y, z)));
            if (screen.z <= 0f) continue;
            minX = Mathf.Min(minX, screen.x);
            minY = Mathf.Min(minY, screen.y);
            maxX = Mathf.Max(maxX, screen.x);
            maxY = Mathf.Max(maxY, screen.y);
        }

        return minX <= maxX && new Rect(minX, minY, maxX - minX, maxY - minY).Contains(Input.mousePosition);
    }

    void ToggleActions()
    {
        if (!IsMenuButtonVisible())
            return;
        bool opening = actions.ClassListContains("is-hidden");
        if (opening && openMenu != null && openMenu != this) openMenu.SetActionsOpen(false);
        SetActionsOpen(opening);
    }

    void SetActionsOpen(bool open)
    {
        ToolkitView.SetVisible(actions, open);
        if (!open)
        {
            ToolkitView.SetVisible(confirmation, false);
            ToolkitView.SetVisible(levelCost, false);
        }
        openMenu = open ? this : openMenu == this ? null : openMenu;
    }

    public void CloseMenu() => SetActionsOpen(false);

    void OnDisable() => CloseMenu();

    void ConfirmDismiss()
    {
        if (dismissButton == null)
        {
            Debug.LogError("Hero is missing its DismissButton component.", hero);
            return;
        }
        dismissButton.Dismiss();
    }

    private void OnButtonClicked()
    {
        m_EconomyManager.TryLevelUp(hero);
        UpdateCostText();
    }

    public void UpdateCostText()
    {
        levelCost.text = $"-{hero.requiredEssence} Essence";
    }

    void RefreshUpgradeButton()
    {
        bool canPurchase = hero.CanLevelUp && m_EconomyManager.Essence.Value >= hero.requiredEssence;
        if (button.enabledSelf != canPurchase)
            button.SetEnabled(canPurchase);
    }

    protected override void Init(EconomyManager economyManager, Hero hero)
    {
        m_EconomyManager = economyManager;
        this.hero = hero;
    }

    void OnDestroy()
    {
        if (openMenu == this) openMenu = null;
        characterSizeSubscription?.Dispose();
    }
}
}
