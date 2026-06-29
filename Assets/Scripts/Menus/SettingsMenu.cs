using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Sisus.Init;

public class SettingsMenu : Menu, IInitializable<GameManager, HeroManager, EnemyManager, LevelManager, GameSettings>
{
    GameSettings m_GameSettings;

    [SerializeField] Slider m_characterSizeSlider;
    [SerializeField] TextMeshProUGUI m_characterSizeValue;


    public void Init(GameManager firstArgument, HeroManager secondArgument, EnemyManager thirdArgument, LevelManager fourthArgument, GameSettings fifthArgument)
    {
        Init (firstArgument, secondArgument, thirdArgument, fourthArgument);
        m_GameSettings = fifthArgument;
    }

    protected override bool Init(Context context) => InitArgs.TryGet<SettingsMenu, GameManager, HeroManager, EnemyManager, LevelManager, GameSettings>(this);

    protected override void Start()
    {
        base.Start();
        InitializeValues();
    }

    void InitializeValues()
    {
        m_characterSizeSlider.value = m_GameSettings.gameSettings.CharacterSize;
        m_characterSizeValue.SetText(m_characterSizeSlider.value.ToString("F2"));
    }

    public void SetCharacterSize(Slider slider)
    {
        m_GameSettings.SetCharacterSize(slider.value);
        m_characterSizeValue.SetText(m_characterSizeSlider.value.ToString("F2"));
    }
}