using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "GameSettings", menuName = "Settings/Game Settings", order = 1)]
public class GameSettingsSO : ScriptableObject
{
    public int StartingGold = 100;
    public float CharacterSize = .7f;
    public const float CharacterSpacingMin = .5f;
    public const float CharacterSpacingMax = 3f;
    [Range(CharacterSpacingMin, CharacterSpacingMax)] public float CharacterSpacing = 2.1f;
    public const float PartyHeightMin = -10f;
    public const float PartyHeightMax = 10f;
    public const float PartySpacingMin = 0f;
    public const float PartySpacingMax = 20f;
    [Range(PartyHeightMin, PartyHeightMax)] public float PartyHeight = -9f;
    [Range(PartySpacingMin, PartySpacingMax)] public float PartySpacing = 13.15f;
    public float Volume = 1f;
    public bool AFKMode = false;
    public bool ShowStartup = true;
    public DialogueMode Dialogue = DialogueMode.Full;

    public LevelingMethod Leveling = LevelingMethod.Manual;
    [Min(.01f)] public float EnemyDifficulty = 1f;

    public Languages Language = Languages.English;

    public void SaveSettings() 
    {
        // todo
    }

    public void LoadFromMemory()
    {
        // todo
    }
}

public enum LevelingMethod { Manual, SemiAutomatic, Automatic }

public enum Languages
{
    English,
    Spanish,
    French,
    German,
    Italian,
    Japanese,
    Chinese,
    Korean
}
}
