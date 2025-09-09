using System;
using TMPro;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.EventSystems;

public class LevelUpButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] TextMeshProUGUI levelCost;   
    Hero hero;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        levelCost.SetText("");
        hero = GetComponentInParent<Hero>();

        TryGetComponent(out Button button);
        if (button != null)
        {
            button.onClick.AddListener(OnButtonClicked);
        }
        else
        {
            Logging.Instance.Log("Button component not found on the parent GameObject.", LoggingLevel.Info);
        }
    }

    private void OnButtonClicked()
    {
        if (hero == null)
            return;
        hero.RequestLevelUp();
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
        UpdateCostText();
    }

    public void UpdateCostText()
    {
        if (hero == null)
            return;

        levelCost.SetText($"-{hero.GetRequiredXP().ToString()}xp");
    }
}
