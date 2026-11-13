using UnityEngine;
using Sisus.Init;
using TMPro;
using UnityEngine.UI;

namespace OverlayHeroes.Runtime
{

public class EnemyCanvas : MonoBehaviour<Enemy>
{
    Enemy m_Enemy;
    //StatusEffectHandler m_StatusEffectHandler;
    protected override void Init(Enemy enemy)
    {
        m_Enemy = enemy;
        //m_StatusEffectHandler = statusEffectHandler;
    }

    [SerializeField] TextMeshProUGUI levelText;

    [SerializeField] Slider m_HealthBar;
    [SerializeField] Slider m_StaminaBar;

    private void Start()
    {
        // Initialize values
        UpdateLevelText(0);
        UpdateHealthBar(m_Enemy.HealthPercentage());
        UpdateStaminaBar(m_Enemy.StaminaPercentage());

        // Subscribe to events
        m_Enemy.currentLevel.OnValueChanged += UpdateLevelText;
        m_Enemy.m_CurrentHealth.OnValueChanged += UpdateHealthBar;
        m_Enemy.m_CurrentStamina.OnValueChanged += UpdateStaminaBar;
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
            m_HealthBar.value = m_Enemy.HealthPercentage();
        }
    }

    void UpdateStaminaBar(float stamina)
    {
        if (m_StaminaBar != null)
        {
            m_StaminaBar.value = m_Enemy.StaminaPercentage();
        }
    }
}
}
