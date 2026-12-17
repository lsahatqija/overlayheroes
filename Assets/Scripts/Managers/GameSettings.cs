using Sisus.Init;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

internal enum MenuPlacement { Bottom, Top }

[Service]
public class GameSettings : MonoBehaviour
{
    private const string LevelingPreference = "LevelingMethod";
    private HeroSpawnPositionService heroPositions;
    private EnemySpawnPositionService enemyPositions;
    public GameSettingsSO gameSettings { get; private set; }

    internal static MenuPlacement CurrentMenuPlacement =>
        PlayerPrefs.GetInt(nameof(MenuPlacement)) == (int)MenuPlacement.Top
            ? MenuPlacement.Top
            : MenuPlacement.Bottom;

    internal static void SetMenuPlacement(MenuPlacement placement)
    {
        PlayerPrefs.SetInt(nameof(MenuPlacement), (int)placement);
        PlayerPrefs.Save();
        RuntimeEvents.MenuPlacementChanged.Publish(placement);
    }

    internal bool TryInitialize(GameSettingsSO defaults)
    {
        if (gameSettings != null)
            return true;
        if (defaults == null)
            return false;

        gameSettings = Instantiate(defaults);
        gameSettings.ShowStartup = PlayerPrefs.GetInt(nameof(GameSettingsSO.ShowStartup), gameSettings.ShowStartup ? 1 : 0) != 0;
        CurrentDialogueMode = gameSettings.Dialogue = (DialogueMode)Mathf.Clamp(PlayerPrefs.GetInt(nameof(DialogueMode), (int)gameSettings.Dialogue), 0, 2);
        int saved = PlayerPrefs.GetInt(LevelingPreference, (int)gameSettings.Leveling);
        if (saved >= (int)LevelingMethod.Manual && saved <= (int)LevelingMethod.Automatic)
            gameSettings.Leveling = (LevelingMethod)saved;

        gameSettings.PartyHeight = Mathf.Clamp(PlayerPrefs.GetFloat(nameof(GameSettingsSO.PartyHeight), gameSettings.PartyHeight),
            GameSettingsSO.PartyHeightMin, GameSettingsSO.PartyHeightMax);
        gameSettings.PartySpacing = Mathf.Clamp(PlayerPrefs.GetFloat(nameof(GameSettingsSO.PartySpacing), gameSettings.PartySpacing),
            GameSettingsSO.PartySpacingMin, GameSettingsSO.PartySpacingMax);
        gameSettings.CharacterSpacing = Mathf.Clamp(PlayerPrefs.GetFloat(nameof(GameSettingsSO.CharacterSpacing), gameSettings.CharacterSpacing),
            GameSettingsSO.CharacterSpacingMin, GameSettingsSO.CharacterSpacingMax);
        AudioListener.volume = gameSettings.Volume;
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

    internal void BindPartyPositions(HeroSpawnPositionService heroes, EnemySpawnPositionService enemies)
    {
        heroPositions = heroes;
        enemyPositions = enemies;
        ApplyPartyPositions();
        ApplyCharacterSpacing();
    }

    public void SetCharacterSpacing(float spacing)
    {
        if (gameSettings == null) return;
        gameSettings.CharacterSpacing = Mathf.Clamp(spacing, GameSettingsSO.CharacterSpacingMin, GameSettingsSO.CharacterSpacingMax);
        SavePositionPreference(nameof(GameSettingsSO.CharacterSpacing), gameSettings.CharacterSpacing);
        ApplyCharacterSpacing();
        RuntimeEvents.CharacterSpacingChanged.Publish(gameSettings.CharacterSpacing);
    }

    void ApplyCharacterSpacing()
    {
        if (heroPositions != null)
            heroPositions.SetSlotSpacing(-gameSettings.CharacterSpacing);
        if (enemyPositions != null)
            enemyPositions.SetSlotSpacing(gameSettings.CharacterSpacing);
    }

    public void SetPartyHeight(float height)
    {
        if (gameSettings == null) return;
        gameSettings.PartyHeight = Mathf.Clamp(height, GameSettingsSO.PartyHeightMin, GameSettingsSO.PartyHeightMax);
        SavePositionPreference(nameof(GameSettingsSO.PartyHeight), gameSettings.PartyHeight);
        ApplyPartyPositions();
    }

    public void SetPartySpacing(float spacing)
    {
        if (gameSettings == null) return;
        gameSettings.PartySpacing = Mathf.Clamp(spacing, GameSettingsSO.PartySpacingMin, GameSettingsSO.PartySpacingMax);
        SavePositionPreference(nameof(GameSettingsSO.PartySpacing), gameSettings.PartySpacing);
        ApplyPartyPositions();
    }

    static void SavePositionPreference(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        PlayerPrefs.Save();
    }

    void ApplyPartyPositions()
    {
        if (heroPositions != null)
            heroPositions.SetPosition(-gameSettings.PartySpacing, gameSettings.PartyHeight);
        if (enemyPositions != null)
            enemyPositions.SetPosition(gameSettings.PartySpacing, gameSettings.PartyHeight);
    }

    public void SetAfkMode(bool enabled)
    {
        if (gameSettings == null) return;
        gameSettings.AFKMode = enabled;
        gameSettings.SaveSettings();
    }

    public void SetShowStartup(bool enabled)
    {
        if (gameSettings == null) return;
        gameSettings.ShowStartup = enabled;
        PlayerPrefs.SetInt(nameof(GameSettingsSO.ShowStartup), enabled ? 1 : 0);
        PlayerPrefs.Save();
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
