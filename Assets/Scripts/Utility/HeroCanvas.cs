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
    ProgressBar m_HealthBar;
    ProgressBar m_StaminaBar;
    ProgressBar m_PoisonBar;
    ProgressBar m_CurseBar;
    ProgressBar m_FreezeBar;
    ProgressBar m_BleedBar;
    VisualElement m_Root;

    private void Start()
    {
        VisualElement root = ToolkitView.Mount(this, "ActorStatus", 10f);
        m_Root = root.Q("root");
        levelText = root.Q<Label>("level");
        m_HealthBar = root.Q<ProgressBar>("health");
        m_StaminaBar = root.Q<ProgressBar>("stamina");
        m_PoisonBar = root.Q<ProgressBar>("poison");
        m_CurseBar = root.Q<ProgressBar>("curse");
        m_FreezeBar = root.Q<ProgressBar>("freeze");
        m_BleedBar = root.Q<ProgressBar>("bleed");
        // Initialize values
        UpdateLevelText(1);
        UpdateHealthBar(m_Hero.HealthPercentage());
        UpdateStaminaBar(m_Hero.StaminaPercentage());

        // Subscribe to events
        m_Hero.currentLevel.OnValueChanged += UpdateLevelText;
        m_Hero.m_CurrentHealth.OnValueChanged += UpdateHealthBar;
        m_Hero.m_CurrentStamina.OnValueChanged += UpdateStaminaBar;
        m_StatusEffectHandler.MetersChanged += UpdateStatusMeters;
        UpdateStatusMeters();
    }

    void LateUpdate() => ToolkitView.PositionAtWorld(m_Root, m_Hero.transform.position, new Vector2(0f, -12f));

    private void OnDestroy()
    {
        m_Hero.currentLevel.OnValueChanged -= UpdateLevelText;
        m_Hero.m_CurrentHealth.OnValueChanged -= UpdateHealthBar;
        m_Hero.m_CurrentStamina.OnValueChanged -= UpdateStaminaBar;
        m_StatusEffectHandler.MetersChanged -= UpdateStatusMeters;
    }

    void UpdateLevelText(int level)
    {
        if (levelText != null)
        {
            levelText.text = $"Lv {level}";
        }
    }

    void UpdateHealthBar(float health)
    {
        if (m_HealthBar != null)
        {
            m_HealthBar.value = m_Hero.HealthPercentage() * 100f;
        }
    }

    void UpdateStaminaBar(float stamina)
    {
        if (m_StaminaBar != null)
        {
            m_StaminaBar.value = m_Hero.StaminaPercentage() * 100f;
        }
    }

    void UpdateStatusMeters()
    {
        SetMeter(m_PoisonBar, m_StatusEffectHandler.m_PoisonMeter);
        SetMeter(m_CurseBar, m_StatusEffectHandler.m_CurseMeter);
        SetMeter(m_FreezeBar, m_StatusEffectHandler.m_FreezeMeter);
        SetMeter(m_BleedBar, m_StatusEffectHandler.m_BleedMeter);
    }

    static void SetMeter(ProgressBar meter, float value)
    {
        if (meter == null) return;
        meter.value = value;
        ToolkitView.SetVisible(meter, value > 0f);
    }
}
}
