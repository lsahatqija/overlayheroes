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

        m_EconomyManager.ExperiencePoints.OnValueChanged += ToggleButton;
        ToggleButton(m_EconomyManager.ExperiencePoints.Value);
    }

    private void OnButtonClicked()
    {
        if (hero.LevelUpAvailable())
        {
            m_EconomyManager.ExperiencePoints.Add(-hero.requiredXP);
            hero.LevelUp();
        }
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
        levelCost.SetText($"-{hero.requiredXP.ToString()}xp");
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Logging.Instance.Log($"Clicked on {hero.GetHeroData().HeroClass}");
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            EventBus.Publish(GameEvent.HeroInspect, hero);
        }
    }

    void ToggleButton(int input)
    {
        button.interactable = input >= hero.requiredXP;
        //levelCost.SetText($"-{hero.requiredXP.ToString()}xp");
    }

    protected override void Init(EconomyManager economyManager, Hero hero)
    {
        m_EconomyManager = economyManager;
        this.hero = hero;
    }
}
}
