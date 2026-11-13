using UnityEngine;
using Sisus.Init;
using TMPro;
using UnityEngine.UI;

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

    [SerializeField] TextMeshProUGUI levelText;

    [SerializeField] Slider m_HealthBar;
    [SerializeField] Slider m_StaminaBar;

    private void Start()
    {
        // Initialize values
        UpdateLevelText(1);
        UpdateHealthBar(m_Hero.HealthPercentage());
        UpdateStaminaBar(m_Hero.StaminaPercentage());

        // Subscribe to events
        m_Hero.currentLevel.OnValueChanged += UpdateLevelText;
        m_Hero.m_CurrentHealth.OnValueChanged += UpdateHealthBar;
        m_Hero.m_CurrentStamina.OnValueChanged += UpdateStaminaBar;
    }

    private void OnDestroy()
    {
        m_Hero.currentLevel.OnValueChanged -= UpdateLevelText;
        m_Hero.m_CurrentHealth.OnValueChanged -= UpdateHealthBar;
        m_Hero.m_CurrentStamina.OnValueChanged -= UpdateStaminaBar;
    }

    void UpdateLevelText(int level)
    {
        if (levelText != null)
        {
            levelText.SetText($"Lv {level}");
        }
    }

    void UpdateHealthBar(float health)
    {
        if (m_HealthBar != null)
        {
            m_HealthBar.value = m_Hero.HealthPercentage();
        }
    }

    void UpdateStaminaBar(float stamina)
    {
        if (m_StaminaBar != null)
        {
            m_StaminaBar.value = m_Hero.StaminaPercentage();
        }
    }
}
}
