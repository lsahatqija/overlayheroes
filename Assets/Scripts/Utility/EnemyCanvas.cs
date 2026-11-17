using UnityEngine;
using Sisus.Init;
using UnityEngine.UIElements;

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

    Label levelText;
    ProgressBar m_HealthBar;
    ProgressBar m_StaminaBar;
    VisualElement m_Root;

    private void Start()
    {
        VisualElement root = ToolkitView.Mount(this, "ActorStatus", 10f);
        m_Root = root.Q("root");
        levelText = root.Q<Label>("level");
        m_HealthBar = root.Q<ProgressBar>("health");
        m_StaminaBar = root.Q<ProgressBar>("stamina");
        // Initialize values
        UpdateLevelText(0);
        UpdateHealthBar(m_Enemy.HealthPercentage());
        UpdateStaminaBar(m_Enemy.StaminaPercentage());

        // Subscribe to events
        m_Enemy.currentLevel.OnValueChanged += UpdateLevelText;
        m_Enemy.m_CurrentHealth.OnValueChanged += UpdateHealthBar;
        m_Enemy.m_CurrentStamina.OnValueChanged += UpdateStaminaBar;
    }

    void LateUpdate() => ToolkitView.PositionAtWorld(m_Root, m_Enemy.transform.position, new Vector2(0f, -12f));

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
            m_HealthBar.value = m_Enemy.HealthPercentage() * 100f;
        }
    }

    void UpdateStaminaBar(float stamina)
    {
        if (m_StaminaBar != null)
        {
            m_StaminaBar.value = m_Enemy.StaminaPercentage() * 100f;
        }
    }

    private void OnDestroy()
    {
        if (m_Enemy == null) return;
        m_Enemy.currentLevel.OnValueChanged -= UpdateLevelText;
        m_Enemy.m_CurrentHealth.OnValueChanged -= UpdateHealthBar;
        m_Enemy.m_CurrentStamina.OnValueChanged -= UpdateStaminaBar;
    }
}
}
