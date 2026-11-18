using System;
using UnityEngine;
using UnityEngine.UIElements;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

public class LevelUpButton : MonoBehaviour<EconomyManager, Hero>
{
    EconomyManager m_EconomyManager;
    Hero hero;

    Label levelCost;
    Button button;
    VisualElement root;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        root = ToolkitView.Mount(this, "HeroActions", 11f).Q("root");
        levelCost = root.Q<Label>("levelCost");
        button = root.Q<Button>("levelUp");
        VisualElement levelUpControl = root.Q("levelUpControl");
        levelUpControl.RegisterCallback<PointerEnterEvent>(_ =>
        {
            UpdateCostText();
            ToolkitView.SetVisible(levelCost, true);
        });
        levelUpControl.RegisterCallback<PointerLeaveEvent>(_ => ToolkitView.SetVisible(levelCost, false));
        button.clicked += OnButtonClicked;
        root.Q<Button>("inspect").clicked += () => EventBus.Publish(GameEvent.HeroInspect, hero);

        m_EconomyManager.Essence.OnValueChanged += ToggleButton;
        ToggleButton(m_EconomyManager.Essence.Value);
    }

    void LateUpdate() => ToolkitView.PositionAtWorld(root, hero.transform.position, new Vector2(-28f, 82f));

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
        if (m_EconomyManager != null) m_EconomyManager.Essence.OnValueChanged -= ToggleButton;
    }
}
}
