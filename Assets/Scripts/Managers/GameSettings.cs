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
        gameSettings = RuntimeAssets.Catalog?.defaultSettings;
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
        RuntimeEvents.CharacterSizeChanged.Publish(gameSettings.CharacterSize);
    }

    public void SetVolume(float volume)
    {
        if (gameSettings == null) return;
        gameSettings.Volume = Mathf.Clamp01(volume);
        AudioListener.volume = gameSettings.Volume;
        gameSettings.SaveSettings();
    }

    public void SetSoundsVolume(float volume)
    {
        if (gameSettings == null) return;
        gameSettings.SoundsVolume = Mathf.Clamp01(volume);
        gameSettings.SaveSettings();
    }

    public void SetAfkMode(bool enabled)
    {
        if (gameSettings == null) return;
        gameSettings.AFKMode = enabled;
        gameSettings.SaveSettings();
    }

    public void SetDialogueEnabled(bool enabled)
    {
        if (gameSettings == null) return;
        gameSettings.DialogueEnabled = enabled;
        gameSettings.SaveSettings();
        RuntimeEvents.DialogueToggled.Publish(enabled);
    }

    public void SetLanguage(Languages language)
    {
        if (gameSettings == null) return;
        gameSettings.Language = language;
        gameSettings.SaveSettings();
    }
}
}
