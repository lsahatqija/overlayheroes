using UnityEngine;
using Sisus.Init;
using UnityEngine.UIElements;
using OverlayHeroes.Core;

namespace OverlayHeroes.Runtime
{

public class XPText : MonoBehaviour<EconomyManager>
{
    EconomyManager m_EconomyManager;
    Label m_xpText;
    System.IDisposable menuPlacementSubscription;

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

    void UpdateText(System.Numerics.BigInteger essence)
    {
        if (m_xpText != null)
        {
            m_xpText.text = essence.ToString();
        }
    }

    void OnDestroy()
    {
        menuPlacementSubscription?.Dispose();
        if (m_EconomyManager != null) m_EconomyManager.Essence.OnValueChanged -= UpdateText;
    }
}
}
