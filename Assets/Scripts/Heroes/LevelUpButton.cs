using System;
using UnityEngine;
using UnityEngine.UIElements;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

public class LevelUpButton : MonoBehaviour<EconomyManager, Hero>
{
    const float AllocationLiftAt1080p = 150f;
    static LevelUpButton openMenu;
    EconomyManager m_EconomyManager;
    Hero hero;

    Label levelCost;
    Button button;
    Button menuButton;
    VisualElement root;
    VisualElement actions;
    VisualElement confirmation;
    VisualElement allocation;
    Label allocationCost;
    readonly System.Collections.Generic.List<Button> allocationChoices = new System.Collections.Generic.List<Button>();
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
        BuildAllocationPanel();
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
        root.Q<Button>("dismiss").clicked += ShowDismissConfirmation;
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
        ToolkitView.PositionAtWorld(root, hero.transform.position + anchorOffset, new Vector2(-68f, verticalPixelOffset));
        bool showMenuButton = IsPointerOverActionArea() || IsPointerOverActor();
        root.EnableInClassList("is-actor-hovered", showMenuButton);
        menuButton.pickingMode = showMenuButton ? PickingMode.Position : PickingMode.Ignore;
        if (openMenu == this && !IsMenuButtonVisible())
            CloseMenu();
        else if (!allocation.ClassListContains("is-hidden"))
            RefreshAllocationPanel();
    }

    bool IsMenuButtonVisible() =>
        menuButton.panel != null && menuButton.visible &&
        root.style.display != DisplayStyle.None && root.resolvedStyle.display != DisplayStyle.None &&
        menuButton.resolvedStyle.display != DisplayStyle.None && menuButton.resolvedStyle.opacity > 0f &&
        menuButton.worldBound.Overlaps(menuButton.panel.visualTree.worldBound);

    void RefreshAnchor() => anchorOffset = ToolkitView.ActorTop(hero) - hero.transform.position;

    bool IsPointerOverActionArea()
    {
        if (root.panel == null) return false;

        Vector2 screen = Input.mousePosition;
        Vector2 point = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
        return root.worldBound.Contains(point);
    }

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
        actions?.SetEnabled(open);
        ToolkitView.SetVisible(actions, open);
        if (!open)
        {
            ToolkitView.SetVisible(levelCost, false);
            ToolkitView.SetVisible(allocation, false);
        }
        openMenu = open ? this : openMenu == this ? null : openMenu;
    }

    public void CloseMenu() => SetActionsOpen(false);

    void OnDisable() => CloseMenu();

    void ShowDismissConfirmation()
    {
        ToolkitView.SetVisible(allocation, false);
        confirmation.BringToFront();
        ToolkitView.SetVisible(confirmation, true);
    }

    void ConfirmDismiss()
    {
        ToolkitView.SetVisible(confirmation, false);
        if (dismissButton == null)
        {
            Debug.LogError("Hero is missing its DismissButton component.", hero);
            return;
        }
        dismissButton.Dismiss();
    }

    private void OnButtonClicked()
    {
        switch (hero.m_HeroManager.Leveling)
        {
            case LevelingMethod.Manual:
                ToolkitView.SetVisible(allocation, allocation.ClassListContains("is-hidden"));
                RefreshAllocationPanel();
                break;
            case LevelingMethod.SemiAutomatic:
                Purchase(AttributeList.None);
                break;
        }
    }

    void BuildAllocationPanel()
    {
        allocation = new VisualElement { name = "attributeAllocation" };
        allocation.AddToClassList("rpg-panel");
        allocation.AddToClassList("attribute-allocation");
        foreach (AttributeList attribute in Attributes.Kinds)
        {
            var row = new VisualElement();
            row.AddToClassList("allocation-row");
            var label = new Label(attribute.ToString());
            label.AddToClassList("allocation-name");
            var leader = new Label(new string('.', 64)) { pickingMode = PickingMode.Ignore };
            leader.AddToClassList("allocation-leader");
            var value = new Label { name = attribute.ToString() };
            value.AddToClassList("allocation-value");
            var add = new Button(() => Purchase(attribute)) { text = "+" };
            add.AddToClassList("rpg-button");
            StatDisplay.AddTooltip(add, () => PreviewText(attribute));
            StatDisplay.AddTooltip(label, () => PreviewText(attribute));
            StatDisplay.AddTooltip(value, () => PreviewText(attribute));
            allocationChoices.Add(add);
            row.Add(label);
            row.Add(leader);
            row.Add(value);
            row.Add(add);
            allocation.Add(row);
        }

        var automatic = new Button(() => Purchase(AttributeList.None)) { text = "Auto" };
        automatic.AddToClassList("rpg-button");
        StatDisplay.AddTooltip(automatic, () => $"Auto selects {LevelingService.Recommend(hero)}.\n{PreviewText(AttributeList.None)}");
        allocationChoices.Add(automatic);
        var footer = new VisualElement();
        footer.AddToClassList("allocation-footer");
        allocationCost = new Label();
        allocationCost.AddToClassList("allocation-cost");
        footer.Add(allocationCost);
        footer.Add(automatic);
        allocation.Add(footer);
        root.Add(allocation);
    }

    void RefreshAllocationPanel()
    {
        if (hero.m_HeroManager.Leveling != LevelingMethod.Manual || !hero.CanLevelUp)
        {
            ToolkitView.SetVisible(allocation, false);
            return;
        }

        Attributes attributes = hero.GetAttributes();
        foreach (AttributeList attribute in Attributes.Kinds)
            allocation.Q<Label>(attribute.ToString()).text = attributes[attribute].ToString();
        allocationCost.text = $"Cost: {hero.requiredEssence:N0} Essence";
        bool canPurchase = CanPurchase();
        foreach (Button choice in allocationChoices)
            choice.SetEnabled(canPurchase);
        if (root.panel == null)
            return;

        Rect bounds = root.panel.visualTree.worldBound;
        Rect anchor = root.worldBound;
        const float overlap = 6f;
        float width = allocation.layout.width;
        if (width > 0f)
        {
            float right = anchor.xMax - overlap;
            float left = right + width <= bounds.xMax ? right : anchor.xMin - width + overlap;
            allocation.style.left = Mathf.Clamp(left, bounds.xMin,
                Mathf.Max(bounds.xMin, bounds.xMax - width)) - anchor.xMin;
        }
        float height = float.IsNaN(allocation.layout.height) ? 0f : allocation.layout.height;
        float lift = bounds.height * (AllocationLiftAt1080p / 1080f);
        allocation.style.top = Mathf.Clamp(anchor.yMin + 24f - lift, bounds.yMin,
            Mathf.Max(bounds.yMin, bounds.yMax - height)) - anchor.yMin;
    }

    string PreviewText(AttributeList choice)
    {
        if (!hero.CanLevelUp)
            return string.Empty;
        AttributeList attribute = choice == AttributeList.None ? LevelingService.Recommend(hero) : choice;
        var before = new System.Collections.Generic.List<(string Name, string Value, string Help, string Icon)>(
            StatDisplay.Rows(hero.GetCurrentStats()));
        var lines = new System.Collections.Generic.List<string> { StatDisplay.AttributeHelp(attribute) };
        int index = 0;
        foreach (var after in StatDisplay.Rows(LevelingService.Preview(hero, attribute)))
        {
            if (after.Value != before[index].Value)
                lines.Add($"{after.Name} {before[index].Value} → {after.Value}");
            index++;
        }
        return string.Join("\n", lines);
    }

    void Purchase(AttributeList choice)
    {
        if (m_EconomyManager.TryLevelUp(hero, choice))
            ToolkitView.SetVisible(allocation, false);
        UpdateCostText();
    }

    bool CanPurchase() => hero.CanLevelUp && m_EconomyManager.Essence.Value >= hero.requiredEssence;

    public void UpdateCostText()
    {
        levelCost.text = $"-{hero.requiredEssence} Essence";
    }

    void RefreshUpgradeButton()
    {
        bool canPurchase = hero.m_HeroManager.Leveling switch
        {
            LevelingMethod.Manual => hero.CanLevelUp,
            LevelingMethod.SemiAutomatic => CanPurchase(),
            _ => false
        };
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
