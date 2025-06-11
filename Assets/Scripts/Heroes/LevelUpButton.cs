using TMPro;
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

        levelCost.SetText(hero.GetRequiredXP().ToString());
    }
}
