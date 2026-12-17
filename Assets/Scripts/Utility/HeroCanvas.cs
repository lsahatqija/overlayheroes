using UnityEngine;
using Sisus.Init;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{

public class HeroCanvas : MonoBehaviour<Hero, StatusEffectHandler>
{
    Hero m_Hero;
    StatusEffectHandler m_StatusEffectHandler;
    protected override void Init(Hero hero, StatusEffectHandler statusEffectHandler)
    {
        m_Hero = hero;
        m_StatusEffectHandler = statusEffectHandler;
    }

    Label levelText;
    Label quipText;
    VisualElement m_HealthFill;
    VisualElement m_StaminaFill;
    VisualElement m_PoisonBar, m_PoisonFill;
    VisualElement m_CurseBar, m_CurseFill;
    VisualElement m_FreezeBar, m_FreezeFill;
    VisualElement m_BleedBar, m_BleedFill;
    VisualElement m_Root;
    ActorModifierGrid m_Modifiers;

    private void Start()
    {
        VisualElement root = ToolkitView.Mount(this, "ActorStatus", 10f);
        m_Root = root.Q("root");
        ToolkitView.SetHierarchyPicking(m_Root, false);
        m_Modifiers = new ActorModifierGrid(root.Q("modifiers"));
        levelText = root.Q<Label>("level");
        quipText = root.Q<Label>("quip");
        m_HealthFill = root.Q("healthFill");
        m_StaminaFill = root.Q("staminaFill");
        m_PoisonBar = root.Q("poison"); m_PoisonFill = root.Q("poisonFill");
        m_CurseBar = root.Q("curse"); m_CurseFill = root.Q("curseFill");
        m_FreezeBar = root.Q("freeze"); m_FreezeFill = root.Q("freezeFill");
        m_BleedBar = root.Q("bleed"); m_BleedFill = root.Q("bleedFill");
        // Initialize values
        UpdateLevelText(m_Hero.currentLevel.Value);
        UpdateResourceBars();

        // Subscribe to events
        m_Hero.currentLevel.OnValueChanged += UpdateLevelText;
        m_Hero.ResourcesChanged += UpdateResourceBars;
        m_StatusEffectHandler.MetersChanged += UpdateStatusMeters;
        UpdateStatusMeters();
    }

    void LateUpdate()
    {
        m_Modifiers.Update(m_Hero.GetCombatantState());
        ToolkitView.PositionAtWorld(m_Root, m_Hero.transform.position, new Vector2(0f, -12f));
        if (quipText.text != m_Hero.CurrentQuip)
        {
            quipText.text = m_Hero.CurrentQuip;
            ToolkitView.SetVisible(quipText, quipText.text.Length > 0);
        }
    }

    private void OnDestroy()
    {
        if (m_Hero == null || m_StatusEffectHandler == null)
            return;
        m_Hero.currentLevel.OnValueChanged -= UpdateLevelText;
        m_Hero.ResourcesChanged -= UpdateResourceBars;
        m_StatusEffectHandler.MetersChanged -= UpdateStatusMeters;
    }

    void UpdateLevelText(int level)
    {
        if (levelText != null)
        {
            levelText.text = level.ToString();
        }
    }

    void UpdateResourceBars()
    {
        ToolkitView.SetPercentFill(m_HealthFill, m_Hero.HealthPercentage());
        ToolkitView.SetPercentFill(m_StaminaFill, m_Hero.StaminaPercentage());
    }

    void UpdateStatusMeters()
    {
        SetMeter(m_PoisonBar, m_PoisonFill, m_StatusEffectHandler.m_PoisonMeter);
        SetMeter(m_CurseBar, m_CurseFill, m_StatusEffectHandler.m_CurseMeter);
        SetMeter(m_FreezeBar, m_FreezeFill, m_StatusEffectHandler.m_FreezeMeter);
        SetMeter(m_BleedBar, m_BleedFill, m_StatusEffectHandler.m_BleedMeter);
    }

    static void SetMeter(VisualElement meter, VisualElement fill, float value)
    {
        if (meter == null) return;
        ToolkitView.SetVerticalPercentFill(fill, value / 100f);
        ToolkitView.SetVisible(meter, value > 0f);
    }
}
}
