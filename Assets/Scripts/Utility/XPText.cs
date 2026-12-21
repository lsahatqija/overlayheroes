using UnityEngine;
using Sisus.Init;
using UnityEngine.UIElements;
using OverlayHeroes.Core;
using BigInteger = System.Numerics.BigInteger;

namespace OverlayHeroes.Runtime
{

public class XPText : MonoBehaviour<EconomyManager>
{
    EconomyManager m_EconomyManager;
    Label m_xpText;
    VisualElement essenceChanges;
    System.IDisposable menuPlacementSubscription;
    System.IDisposable essenceChangeSubscription;

    protected override void Init(EconomyManager economyManager)
    {
        this.m_EconomyManager = economyManager;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        m_EconomyManager.Essence.OnValueChanged += UpdateText;
        VisualElement hud = ToolkitView.Mount(this, "Hud", 101f);
        VisualElement controls = hud.Q("root");
        controls.EnableInClassList("hud-controls-top", GameSettings.CurrentMenuPlacement == MenuPlacement.Top);
        menuPlacementSubscription = RuntimeEvents.MenuPlacementChanged.Subscribe(
            placement => controls.EnableInClassList("hud-controls-top", placement == MenuPlacement.Top));
        m_xpText = hud.Q<Label>("essence");
        essenceChanges = hud.Q("essenceChanges");
        essenceChangeSubscription = m_EconomyManager.EssenceChanged.Subscribe(ShowEssenceChange);
        hud.Q<Button>("inventoryButton").SetEnabled(false);
        hud.Q<Label>("hideTooltip").text = $"Hide ({HideBehavior.Shortcut})";
        BindMenuButtons(hud);
        UpdateText(m_EconomyManager.Essence.Value);
    }

    void BindMenuButtons(VisualElement hud)
    {
        var tarotMenu = FindFirstObjectByType<TarotMenu>();
        var settingsMenu = FindFirstObjectByType<SettingsMenu>();

        if (tarotMenu != null)
            hud.Q<Button>("tarotButton").clicked += tarotMenu.ToggleMenu;
        if (settingsMenu != null)
        {
            hud.Q<Button>("settingsButton").clicked += settingsMenu.ToggleMenu;
            hud.Q<Button>("quitButton").clicked += settingsMenu.ShowQuitConfirmation;
        }

        hud.Q<Button>("hideButton").clicked += () => RuntimeEvents.ToggleGameVisibility.Publish(Unit.Value);
    }

    void ShowEssenceChange(BigInteger change)
    {
        var popup = new VisualElement { pickingMode = PickingMode.Ignore };
        popup.AddToClassList("essence-change");
        var label = new Label(change.Sign > 0 ? $"+{change}" : change.ToString())
        {
            pickingMode = PickingMode.Ignore,
            enableRichText = false
        };
        label.AddToClassList("essence-change-amount");
        label.EnableInClassList("essence-change-spent", change.Sign < 0);
        popup.Add(label);

        popup.RegisterCallback<GeometryChangedEvent>(StartEssenceChangeAnimation);
        essenceChanges.Insert(0, popup);
    }

    static void StartEssenceChangeAnimation(GeometryChangedEvent evt)
    {
        var popup = (VisualElement)evt.currentTarget;
        popup.UnregisterCallback<GeometryChangedEvent>(StartEssenceChangeAnimation);
        popup.schedule.Execute(() =>
        {
            popup.AddToClassList("essence-change-floating");
            popup.schedule.Execute(popup.RemoveFromHierarchy).StartingIn(2000);
        });
    }

    void UpdateText(BigInteger essence)
    {
        if (m_xpText != null)
        {
            m_xpText.text = essence.ToString();
        }
    }

    void OnDestroy()
    {
        menuPlacementSubscription?.Dispose();
        essenceChangeSubscription?.Dispose();
        if (m_EconomyManager != null) m_EconomyManager.Essence.OnValueChanged -= UpdateText;
    }
}
}
