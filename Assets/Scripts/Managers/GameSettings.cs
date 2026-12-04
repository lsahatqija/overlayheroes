using Sisus.Init;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[Service]
public class GameSettings : MonoBehaviour
{
    private const string LevelingPreference = "LevelingMethod";
    public GameSettingsSO gameSettings { get; private set; }

    internal bool TryInitialize(GameSettingsSO defaults)
    {
        if (gameSettings != null)
            return true;
        if (defaults == null)
            return false;

        gameSettings = Instantiate(defaults);
        CurrentDialogueMode = gameSettings.Dialogue = (DialogueMode)Mathf.Clamp(PlayerPrefs.GetInt(nameof(DialogueMode), (int)gameSettings.Dialogue), 0, 2);
        int saved = PlayerPrefs.GetInt(LevelingPreference, (int)gameSettings.Leveling);
        if (saved >= (int)LevelingMethod.Manual && saved <= (int)LevelingMethod.Automatic)
            gameSettings.Leveling = (LevelingMethod)saved;

        LoadDefaults();
        RuntimeEvents.SettingsReady.PublishSafely(OverlayHeroes.Core.Unit.Value, Debug.LogException);
        return true;
    }

    void OnDestroy()
    {
        if (gameSettings != null)
            Destroy(gameSettings);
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

    public static DialogueMode CurrentDialogueMode { get; private set; } = DialogueMode.Full;

    public void SetDialogueMode(DialogueMode mode)
    {
        if (gameSettings == null) return;
        CurrentDialogueMode = gameSettings.Dialogue = mode;
        PlayerPrefs.SetInt(nameof(DialogueMode), (int)mode);
        PlayerPrefs.Save();
        RuntimeEvents.DialogueModeChanged.Publish(mode);
    }

    public void SetLevelingMethod(LevelingMethod method)
    {
        if (gameSettings == null) return;
        gameSettings.Leveling = method;
        PlayerPrefs.SetInt(LevelingPreference, (int)method);
        PlayerPrefs.Save();
    }

    public void SetLanguage(Languages language)
    {
        if (gameSettings == null) return;
        gameSettings.Language = language;
        gameSettings.SaveSettings();
    }
}
}
