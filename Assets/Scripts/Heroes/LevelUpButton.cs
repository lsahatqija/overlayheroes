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
    VisualElement root;
    VisualElement actions;
    VisualElement confirmation;
    DismissButton dismissButton;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        root = ToolkitView.Mount(this, "HeroActions", 11f).Q("root");
        levelCost = root.Q<Label>("levelCost");
        button = root.Q<Button>("levelUp");
        actions = root.Q("actions");
        confirmation = root.Q("dismissConfirmation");
        dismissButton = hero.GetComponentInChildren<DismissButton>(true);
        root.Q<Button>("menuButton").clicked += ToggleActions;
        VisualElement levelUpControl = root.Q("levelUpControl");
        levelUpControl.RegisterCallback<PointerEnterEvent>(_ =>
        {
            UpdateCostText();
            ToolkitView.SetVisible(levelCost, true);
        });
        levelUpControl.RegisterCallback<PointerLeaveEvent>(_ => ToolkitView.SetVisible(levelCost, false));
        button.clicked += OnButtonClicked;
        root.Q<Button>("inspect").clicked += () => EventBus.Publish(GameEvent.HeroInspect, hero);
        root.Q<Button>("dismiss").clicked += () => ToolkitView.SetVisible(confirmation, true);
        root.Q<Button>("cancelDismiss").clicked += () => ToolkitView.SetVisible(confirmation, false);
        root.Q<Button>("confirmDismiss").clicked += ConfirmDismiss;
        SetActionsOpen(false);

        m_EconomyManager.Essence.OnValueChanged += ToggleButton;
        ToggleButton(m_EconomyManager.Essence.Value);
    }

    void LateUpdate() => ToolkitView.PositionAtWorld(root, ToolkitView.ActorTop(hero), new Vector2(-55f, 12f));

    void ToggleActions()
    {
        bool opening = actions.ClassListContains("is-hidden");
        if (opening && openMenu != null && openMenu != this) openMenu.SetActionsOpen(false);
        SetActionsOpen(opening);
    }

    void SetActionsOpen(bool open)
    {
        ToolkitView.SetVisible(actions, open);
        if (!open) ToolkitView.SetVisible(confirmation, false);
        openMenu = open ? this : openMenu == this ? null : openMenu;
    }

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

    void ToggleButton(long input)
    {
        button.SetEnabled(hero.CanLevelUp && input >= hero.requiredEssence);
    }

    protected override void Init(EconomyManager economyManager, Hero hero)
    {
        m_EconomyManager = economyManager;
        this.hero = hero;
    }

    void OnDestroy()
    {
        if (openMenu == this) openMenu = null;
        if (m_EconomyManager != null) m_EconomyManager.Essence.OnValueChanged -= ToggleButton;
    }
}
}
