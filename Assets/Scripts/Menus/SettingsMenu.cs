using UnityEngine;
using UnityEngine.UIElements;
using Sisus.Init;
using System;
using System.Linq;

namespace OverlayHeroes.Runtime
{

public class SettingsMenu : Menu, IInitializable<GameManager, GameSettings>
{
    GameSettings m_GameSettings;

    Slider m_characterSizeSlider;
    Slider m_masterVolumeSlider;
    Label m_characterSizeValue;
    Label m_masterVolumeValue;

    public void Init(GameManager gameManager, GameSettings gameSettings)
    {
        Init(gameManager);
        m_GameSettings = gameSettings;
    }

    protected override bool Init(Context context) => InitArgs.TryGet<SettingsMenu, GameManager, GameSettings>(this);

    protected override void Start()
    {
        base.Start();
        m_root = ToolkitView.Mount(this, "Settings").Q("root");
        ToolkitView.SetOpen(m_root.Q("drawer"), m_menuOpen);
        m_root.Q<Button>("toggleButton").clicked += ToggleMenu;
        m_characterSizeSlider = m_root.Q<Slider>("characterSize");
        m_characterSizeValue = m_root.Q<Label>("characterSizeValue");
        m_masterVolumeSlider = m_root.Q<Slider>("masterVolume");
        m_masterVolumeValue = m_root.Q<Label>("masterVolumeValue");
        m_characterSizeSlider.RegisterValueChangedCallback(evt => SetCharacterSize(evt.newValue));
        m_masterVolumeSlider.RegisterValueChangedCallback(evt => SetMasterVolume(evt.newValue));
        m_root.Q<Toggle>("afkMode").RegisterValueChangedCallback(evt => m_GameSettings.SetAfkMode(evt.newValue));
        m_root.Q<Toggle>("showDialogue").RegisterValueChangedCallback(evt => m_GameSettings.SetDialogueEnabled(evt.newValue));
        DropdownField language = m_root.Q<DropdownField>("language");
        language.choices = Enum.GetNames(typeof(Languages)).ToList();
        language.RegisterValueChangedCallback(evt => m_GameSettings.SetLanguage((Languages)Enum.Parse(typeof(Languages), evt.newValue)));
        InitializeValues();
    }

    void InitializeValues()
    {
        m_characterSizeSlider.value = m_GameSettings.gameSettings.CharacterSize;
        m_characterSizeValue.text = m_characterSizeSlider.value.ToString("F2");
        m_masterVolumeSlider.value = m_GameSettings.gameSettings.Volume;
        m_masterVolumeValue.text = $"{m_masterVolumeSlider.value * 100f:F0}%";
        m_root.Q<Toggle>("afkMode").value = m_GameSettings.gameSettings.AFKMode;
        m_root.Q<Toggle>("showDialogue").value = m_GameSettings.gameSettings.DialogueEnabled;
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
}
}
