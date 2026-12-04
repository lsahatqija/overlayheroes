using UnityEngine;
using UnityEngine.UIElements;
using Sisus.Init;
using System;
using System.Linq;
using OverlayHeroes.Core;

namespace OverlayHeroes.Runtime
{

public class SettingsMenu : Menu, IInitializable<GameManager, GameSettings>
{
    GameSettings m_GameSettings;

    internal bool HasStartupView => m_characterSizeSlider?.panel != null;
    IDisposable settingsReadySubscription;

    Slider m_characterSizeSlider;
    Slider m_masterVolumeSlider;
    Slider m_soundsVolumeSlider;
    Label m_characterSizeValue;
    Label m_masterVolumeValue;
    Label m_soundsVolumeValue;

    public void Init(GameManager gameManager, GameSettings gameSettings)
    {
        Init(gameManager);
        m_GameSettings = gameSettings;
    }

    protected override bool Init(Context context) => InitArgs.TryGet<SettingsMenu, GameManager, GameSettings>(this);

    protected override void Start()
    {
        base.Start();
        m_root = ToolkitView.Mount(this, "Settings", 100f).Q("root");
        ToolkitView.SetDrawerOpen(m_root.Q("drawer"), m_menuOpen);
        m_root.Q<Button>("toggleButton").clicked += ToggleMenu;
        m_root.Q<Button>("hideButton").clicked += () => RuntimeEvents.ToggleGameVisibility.Publish(Unit.Value);
        VisualElement quitConfirmation = m_root.Q("quitConfirmation");
        m_root.Q<Button>("quitButton").clicked += () => ToolkitView.SetVisible(quitConfirmation, true);
        m_root.Q<Button>("cancelQuit").clicked += () => ToolkitView.SetVisible(quitConfirmation, false);
        m_root.Q<Button>("confirmQuit").clicked += Application.Quit;
        m_characterSizeSlider = m_root.Q<Slider>("characterSize");
        m_characterSizeValue = m_root.Q<Label>("characterSizeValue");
        m_masterVolumeSlider = m_root.Q<Slider>("masterVolume");
        m_masterVolumeValue = m_root.Q<Label>("masterVolumeValue");
        m_soundsVolumeSlider = m_root.Q<Slider>("soundsVolume");
        m_soundsVolumeValue = m_root.Q<Label>("soundsVolumeValue");
        m_characterSizeSlider.RegisterValueChangedCallback(evt => SetCharacterSize(evt.newValue));
        m_masterVolumeSlider.RegisterValueChangedCallback(evt => SetMasterVolume(evt.newValue));
        m_soundsVolumeSlider.RegisterValueChangedCallback(evt => SetSoundsVolume(evt.newValue));
        m_root.Q<Toggle>("afkMode").RegisterValueChangedCallback(evt => m_GameSettings.SetAfkMode(evt.newValue));
        var dialogue = m_root.Q<DropdownField>("showDialogue");
        dialogue.choices = new System.Collections.Generic.List<string> { "Off", "Quips", "Full" };
        dialogue.RegisterValueChangedCallback(_ => m_GameSettings.SetDialogueMode((DialogueMode)dialogue.index));
        DropdownField language = m_root.Q<DropdownField>("language");
        language.choices = Enum.GetNames(typeof(Languages)).ToList();
        language.RegisterValueChangedCallback(evt => m_GameSettings.SetLanguage((Languages)Enum.Parse(typeof(Languages), evt.newValue)));
        DropdownField leveling = m_root.Q<DropdownField>("leveling");
        leveling.choices = new System.Collections.Generic.List<string> { "Manual", "Semi-automatic", "Automatic" };
        leveling.RegisterValueChangedCallback(_ => m_GameSettings.SetLevelingMethod((LevelingMethod)leveling.index));
        Button sell = m_root.Q<Button>("sellLoot");
        sell.clicked += () =>
        {
            var economy = m_GameManager?.Economy;
            if (economy == null)
                return;
            var items = new System.Collections.Generic.List<FoundItem>(economy.Items);
            foreach (FoundItem item in items)
                economy.TrySellItem(item);
            m_root.Q<Label>("lootValue").text = items.Count == 0 ? "No loot to sell" : $"Sold {items.Count} item{(items.Count == 1 ? "" : "s")}";
        };
        settingsReadySubscription = RuntimeEvents.SettingsReady.Subscribe(_ => InitializeValues());
        InitializeValues();
    }

    void OnDestroy() => settingsReadySubscription?.Dispose();

    void InitializeValues()
    {
        if (m_GameSettings.gameSettings == null)
            return;
        m_root.Q<DropdownField>("leveling").SetValueWithoutNotify(
            m_root.Q<DropdownField>("leveling").choices[(int)m_GameSettings.gameSettings.Leveling]);
        m_characterSizeSlider.value = m_GameSettings.gameSettings.CharacterSize;
        m_characterSizeValue.text = m_characterSizeSlider.value.ToString("F2");
        m_masterVolumeSlider.value = m_GameSettings.gameSettings.Volume;
        m_masterVolumeValue.text = $"{m_masterVolumeSlider.value * 100f:F0}%";
        m_soundsVolumeSlider.value = m_GameSettings.gameSettings.SoundsVolume;
        m_soundsVolumeValue.text = $"{m_soundsVolumeSlider.value * 100f:F0}%";
        m_root.Q<Toggle>("afkMode").value = m_GameSettings.gameSettings.AFKMode;
        m_root.Q<DropdownField>("showDialogue").index = (int)m_GameSettings.gameSettings.Dialogue;
        m_root.Q<DropdownField>("language").value = m_GameSettings.gameSettings.Language.ToString();
    }

    public void SetCharacterSize(float value)
    {
        m_GameSettings.SetCharacterSize(value);
        m_characterSizeValue.text = value.ToString("F2");
    }

    void SetMasterVolume(float value)
    {
        m_GameSettings.SetVolume(value);
        m_masterVolumeValue.text = $"{value * 100f:F0}%";
    }

    void SetSoundsVolume(float value)
    {
        m_GameSettings.SetSoundsVolume(value);
        m_soundsVolumeValue.text = $"{value * 100f:F0}%";
    }
}
}
