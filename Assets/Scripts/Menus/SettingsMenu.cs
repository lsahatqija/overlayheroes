using UnityEngine;
using UnityEngine.UIElements;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

public class SettingsMenu : Menu, IInitializable<GameManager, GameSettings>
{
    GameSettings m_GameSettings;

    Slider m_characterSizeSlider;
    Label m_characterSizeValue;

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
        ToolkitView.SetVisible(m_root, m_menuOpen);
        m_characterSizeSlider = m_root.Q<Slider>("characterSize");
        m_characterSizeValue = m_root.Q<Label>("characterSizeValue");
        m_characterSizeSlider.RegisterValueChangedCallback(evt => SetCharacterSize(evt.newValue));
        m_root.Q<Button>("closeButton").clicked += ToggleMenu;
        InitializeValues();
    }

    void InitializeValues()
    {
        m_characterSizeSlider.value = m_GameSettings.gameSettings.CharacterSize;
        m_characterSizeValue.text = m_characterSizeSlider.value.ToString("F2");
    }

    public void SetCharacterSize(float value)
    {
        m_GameSettings.SetCharacterSize(value);
        m_characterSizeValue.text = value.ToString("F2");
    }
}
}
