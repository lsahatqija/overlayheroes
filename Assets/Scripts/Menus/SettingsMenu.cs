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
    IDisposable gameStateSubscription;
    DropdownField gameMode;
    VisualElement gameModeConfirmation;
    Label gameModeQuestion;
    GameModeSelection pendingMode;

    Slider m_characterSizeSlider;
    Slider m_characterSpacingSlider;
    Slider m_partyHeightSlider;
    Slider m_partySpacingSlider;
    Slider m_volumeSlider;
    Label m_characterSizeValue;
    Label m_characterSpacingValue;
    Label m_partyHeightValue;
    Label m_partySpacingValue;
    Label m_volumeValue;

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
        ToolkitView.SetOpen(m_root.Q("drawer"), m_menuOpen);
        BindCloseButtons();
        VisualElement quitConfirmation = m_root.Q("quitConfirmation");
        m_root.Q<Button>("cancelQuit").clicked += () => ToolkitView.SetVisible(quitConfirmation, false);
        m_root.Q<Button>("confirmQuit").clicked += Application.Quit;
        m_characterSizeSlider = m_root.Q<Slider>("characterSize");
        m_characterSizeValue = m_root.Q<Label>("characterSizeValue");
        m_characterSpacingSlider = m_root.Q<Slider>("characterSpacing");
        m_characterSpacingValue = m_root.Q<Label>("characterSpacingValue");
        m_partyHeightSlider = m_root.Q<Slider>("partyHeight");
        m_partyHeightValue = m_root.Q<Label>("partyHeightValue");
        m_partySpacingSlider = m_root.Q<Slider>("partySpacing");
        m_partySpacingValue = m_root.Q<Label>("partySpacingValue");
        m_volumeSlider = m_root.Q<Slider>("volume");
        m_volumeValue = m_root.Q<Label>("volumeValue");
        m_characterSizeSlider.RegisterValueChangedCallback(evt => SetCharacterSize(evt.newValue));
        m_characterSpacingSlider.RegisterValueChangedCallback(evt =>
        {
            m_GameSettings.SetCharacterSpacing(evt.newValue);
            m_characterSpacingValue.text = evt.newValue.ToString("F2");
        });
        m_partyHeightSlider.RegisterValueChangedCallback(evt =>
        {
            m_GameSettings.SetPartyHeight(evt.newValue);
            m_partyHeightValue.text = evt.newValue.ToString("F2");
        });
        m_partySpacingSlider.RegisterValueChangedCallback(evt =>
        {
            m_GameSettings.SetPartySpacing(evt.newValue);
            m_partySpacingValue.text = evt.newValue.ToString("F2");
        });
        m_volumeSlider.RegisterValueChangedCallback(evt => SetVolume(evt.newValue));
        m_root.Q<Toggle>("afkMode").RegisterValueChangedCallback(evt => m_GameSettings.SetAfkMode(evt.newValue));
        m_root.Q<Toggle>("showStartup").RegisterValueChangedCallback(evt => m_GameSettings.SetShowStartup(evt.newValue));
        var dialogue = m_root.Q<DropdownField>("showDialogue");
        dialogue.choices = new System.Collections.Generic.List<string> { "Off", "Quips", "Full" };
        dialogue.RegisterValueChangedCallback(_ => m_GameSettings.SetDialogueMode((DialogueMode)dialogue.index));
        DropdownField language = m_root.Q<DropdownField>("language");
        language.choices = Enum.GetNames(typeof(Languages)).ToList();
        language.RegisterValueChangedCallback(evt => m_GameSettings.SetLanguage((Languages)Enum.Parse(typeof(Languages), evt.newValue)));
        DropdownField leveling = m_root.Q<DropdownField>("leveling");
        leveling.choices = new System.Collections.Generic.List<string> { "Manual", "Semi-automatic", "Automatic" };
        leveling.RegisterValueChangedCallback(_ => m_GameSettings.SetLevelingMethod((LevelingMethod)leveling.index));
        DropdownField menuPlacement = m_root.Q<DropdownField>("menuPlacement");
        menuPlacement.choices = Enum.GetNames(typeof(MenuPlacement)).ToList();
        menuPlacement.SetValueWithoutNotify(GameSettings.CurrentMenuPlacement.ToString());
        menuPlacement.RegisterValueChangedCallback(_ => GameSettings.SetMenuPlacement((MenuPlacement)menuPlacement.index));
        if (GameManager.DevelopmentModesAvailable)
            BindGameMode();
        settingsReadySubscription = RuntimeEvents.SettingsReady.Subscribe(_ => InitializeValues());
        InitializeValues();
    }

    void BindGameMode()
    {
        ToolkitView.SetVisible(m_root.Q("gameModeRow"), true);
        gameMode = m_root.Q<DropdownField>("gameMode");
        gameMode.choices = Enum.GetNames(typeof(GameModeSelection)).ToList();
        gameModeConfirmation = m_root.Q("gameModeConfirmation");
        gameModeQuestion = m_root.Q<Label>("gameModeQuestion");
        Button cancel = m_root.Q<Button>("cancelGameMode");
        cancel.clicked += () =>
        {
            ToolkitView.SetVisible(gameModeConfirmation, false);
            gameMode.Focus();
        };
        m_root.Q<Button>("confirmGameMode").clicked += () =>
        {
            if (m_GameManager.TrySelectMode(pendingMode))
                CloseAllMenus();
            else
                gameModeQuestion.text = $"Could not switch to {pendingMode}.";
        };
        gameMode.RegisterValueChangedCallback(evt =>
        {
            RefreshGameMode();
            if (!Enum.TryParse(evt.newValue, out GameModeSelection selection) || selection == m_GameManager.SelectedMode)
                return;
            if (m_GameManager.CurrentGameState == GameState.Menu)
            {
                m_GameManager.TrySelectMode(selection);
                return;
            }

            pendingMode = selection;
            gameModeQuestion.text = $"Switch to {selection}? Your current progress will be saved.";
            ToolkitView.SetVisible(m_root.Q("quitConfirmation"), false);
            ToolkitView.SetVisible(gameModeConfirmation, true);
            cancel.Focus();
        });
        gameStateSubscription = RuntimeEvents.GameStateChanged.Subscribe(_ => RefreshGameMode());
        RefreshGameMode();
    }

    void RefreshGameMode()
    {
        gameMode.SetValueWithoutNotify(m_GameManager.SelectedMode.ToString());
        gameMode.SetEnabled(m_GameManager.ChaosAvailable);
    }

    internal void ShowQuitConfirmation()
    {
        ToolkitView.SetVisible(gameModeConfirmation, false);
        ToolkitView.SetVisible(m_root.Q("quitConfirmation"), true);
    }

    public override void ToggleMenu()
    {
        base.ToggleMenu();
        if (m_menuOpen)
            return;
        ToolkitView.SetVisible(m_root?.Q("quitConfirmation"), false);
        ToolkitView.SetVisible(gameModeConfirmation, false);
    }

    void OnDestroy()
    {
        settingsReadySubscription?.Dispose();
        gameStateSubscription?.Dispose();
    }

    void InitializeValues()
    {
        if (m_GameSettings.gameSettings == null)
            return;
        m_root.Q<DropdownField>("leveling").SetValueWithoutNotify(
            m_root.Q<DropdownField>("leveling").choices[(int)m_GameSettings.gameSettings.Leveling]);
        m_characterSizeSlider.value = m_GameSettings.gameSettings.CharacterSize;
        m_characterSizeValue.text = m_characterSizeSlider.value.ToString("F2");
        m_characterSpacingSlider.SetValueWithoutNotify(m_GameSettings.gameSettings.CharacterSpacing);
        m_characterSpacingValue.text = m_characterSpacingSlider.value.ToString("F2");
        m_partyHeightSlider.SetValueWithoutNotify(m_GameSettings.gameSettings.PartyHeight);
        m_partyHeightValue.text = m_partyHeightSlider.value.ToString("F2");
        m_partySpacingSlider.SetValueWithoutNotify(m_GameSettings.gameSettings.PartySpacing);
        m_partySpacingValue.text = m_partySpacingSlider.value.ToString("F2");
        m_volumeSlider.SetValueWithoutNotify(m_GameSettings.gameSettings.Volume);
        m_volumeValue.text = $"{m_volumeSlider.value * 100f:F0}%";
        m_root.Q<Toggle>("afkMode").value = m_GameSettings.gameSettings.AFKMode;
        m_root.Q<Toggle>("showStartup").SetValueWithoutNotify(m_GameSettings.gameSettings.ShowStartup);
        m_root.Q<DropdownField>("showDialogue").index = (int)m_GameSettings.gameSettings.Dialogue;
        m_root.Q<DropdownField>("language").value = m_GameSettings.gameSettings.Language.ToString();
    }

    public void SetCharacterSize(float value)
    {
        m_GameSettings.SetCharacterSize(value);
        m_characterSizeValue.text = value.ToString("F2");
    }

    void SetVolume(float value)
    {
        m_GameSettings.SetVolume(value);
        m_volumeValue.text = $"{value * 100f:F0}%";
    }
}
}
