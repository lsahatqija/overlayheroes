using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{

public class EnemyCanvas : MonoBehaviour
{
    Enemy m_Enemy;
    StatusEffectHandler m_StatusEffectHandler;

    Label levelText;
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
        m_Enemy = GetComponentInParent<Enemy>();
        m_StatusEffectHandler = GetComponentInParent<StatusEffectHandler>();
        if (m_Enemy == null)
        {
            Debug.LogError("EnemyCanvas must be parented below an Enemy.", this);
            enabled = false;
            return;
        }

        VisualElement root = ToolkitView.Mount(this, "ActorStatus", 10f);
        m_Root = root.Q("root");
        ToolkitView.SetHierarchyPicking(m_Root, false);
        m_Modifiers = new ActorModifierGrid(root.Q("modifiers"));
        levelText = root.Q<Label>("level");
        m_HealthFill = root.Q("healthFill");
        m_StaminaFill = root.Q("staminaFill");
        m_PoisonBar = root.Q("poison"); m_PoisonFill = root.Q("poisonFill");
        m_CurseBar = root.Q("curse"); m_CurseFill = root.Q("curseFill");
        m_FreezeBar = root.Q("freeze"); m_FreezeFill = root.Q("freezeFill");
        m_BleedBar = root.Q("bleed"); m_BleedFill = root.Q("bleedFill");
        // Initialize values
        UpdateLevelText(m_Enemy.currentLevel.Value);
        UpdateResourceBars();

        // Subscribe to events
        m_Enemy.currentLevel.OnValueChanged += UpdateLevelText;
        m_Enemy.ResourcesChanged += UpdateResourceBars;
        if (m_StatusEffectHandler != null)
        {
            m_StatusEffectHandler.MetersChanged += UpdateStatusMeters;
            UpdateStatusMeters();
        }
    }

    void LateUpdate()
    {
        m_Modifiers.Update(m_Enemy.GetCombatantState());
        ToolkitView.PositionAtWorld(m_Root, m_Enemy.transform.position, new Vector2(0f, -12f));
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
        ToolkitView.SetPercentFill(m_HealthFill, m_Enemy.HealthPercentage());
        ToolkitView.SetPercentFill(m_StaminaFill, m_Enemy.StaminaPercentage());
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

    private void OnDestroy()
    {
        if (m_Enemy == null) return;
        m_Enemy.currentLevel.OnValueChanged -= UpdateLevelText;
        m_Enemy.ResourcesChanged -= UpdateResourceBars;
        if (m_StatusEffectHandler != null) m_StatusEffectHandler.MetersChanged -= UpdateStatusMeters;
    }
}
}
