using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "GameSettings", menuName = "Settings/Game Settings", order = 1)]
public class GameSettingsSO : ScriptableObject
{
    public int StartingGold = 100;
    public float CharacterSize = .7f;
    public float Volume = 1f;
    public float SoundsVolume = 1f;
    public bool AFKMode = false;
    public bool DialogueEnabled = true;
    public bool QuipsEnabled = true;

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
