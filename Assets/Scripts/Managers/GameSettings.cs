using Sisus.Init;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[Service]
public class GameSettings : MonoBehaviour
{
    public GameSettingsSO gameSettings { get; private set; }

    private void Start()
    {
        Initialize();
    }

    private void Initialize()
    {
        gameSettings = Resources.Load<GameSettingsSO>("Settings/GameSettings");
        if (gameSettings != null)
        {
            gameSettings = Instantiate(gameSettings);
        }

        LoadDefaults();
    }

    public void LoadDefaults()
    {
        SetCharacterSize(Constants.CHARACTER_SIZE_DEFAULT);
    }

    public void SetCharacterSize(float size)
    {
        if (gameSettings == null)
            return;
        
        gameSettings.CharacterSize = Mathf.Clamp(size, Constants.CHARACTER_SIZE_MIN, Constants.CHARACTER_SIZE_MAX);
        gameSettings.SaveSettings();
        EventBus.Publish(GameEvent.CharacterSizeChanged, size);
    }
}
}
