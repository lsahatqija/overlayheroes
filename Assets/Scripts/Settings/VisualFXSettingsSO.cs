using UnityEngine;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "VisualFXSettingsSO", menuName = "Settings/VisualFXSettingsSO", order = 1)]
public class VisualFXSettingsSO : ScriptableObject
{
    public Color PhysicalDamageColor = new Color(.8f, .8f, .8f, 1f);
    public Color MagicDamageColor = new Color(.37f, .68f, .96f, 1f);
    public Color HealColor = new Color(1f, .95f, .6f, 1f);
    public Color MissColor = new Color(.5f, .5f, .5f, 1f);
    public Color FreezeDamageColor = new Color(.8f, .98f, .98f, 1f);
    public Color PoisonDamageColor = new Color(0.63f, .887f, .372f, 1f); // Light green
    public Color CurseDamageColor = new Color(0.877f, .294f, 0.877f, 1); // Purple
    public Color BleedDamageColor = new Color(.877f, .161f, .161f, 1f); // Red

    public float TimeOnScreen = 2f;
    public float NumberSpeed = .45f;
    public float HeightOffset = 4f;
}
}
