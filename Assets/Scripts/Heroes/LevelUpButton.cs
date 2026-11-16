using System;
using TMPro;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

public class LevelUpButton : MonoBehaviour<EconomyManager, Hero>, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    EconomyManager m_EconomyManager;
    Hero hero;

    [SerializeField] TextMeshProUGUI levelCost;
    Button button;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        levelCost.SetText("");

        TryGetComponent(out button);
        if (button != null)
            button.onClick.AddListener(OnButtonClicked);
        else
            Logging.Instance.Log("Button component not found on the parent GameObject.", LoggingLevel.Info);

        m_EconomyManager.Essence.OnValueChanged += ToggleButton;
        ToggleButton(m_EconomyManager.Essence.Value);
    }

    private void OnButtonClicked()
    {
        m_EconomyManager.TryLevelUp(hero);
        UpdateCostText();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {        
        levelCost.gameObject.SetActive(true); 
        UpdateCostText();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        levelCost.gameObject.SetActive(false);
    }

    public void UpdateCostText()
    {
        levelCost.SetText($"-{hero.requiredEssence} Essence");
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Logging.Instance.Log($"Clicked on {hero.GetHeroData().HeroClass}");
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            EventBus.Publish(GameEvent.HeroInspect, hero);
        }
    }

    void ToggleButton(long input)
    {
        button.interactable = hero.CanLevelUp && input >= hero.requiredEssence;
    }

    protected override void Init(EconomyManager economyManager, Hero hero)
    {
        m_EconomyManager = economyManager;
        this.hero = hero;
    }
}
}
