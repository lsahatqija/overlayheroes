using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class DismissButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] TextMeshProUGUI dismissText;
    Hero hero;
    bool dismissalPrimed;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        hero = GetComponentInParent<Hero>();
        dismissText.SetText("");
        dismissalPrimed = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        dismissText.SetText("Dismiss?");
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        dismissText.SetText("");
        dismissalPrimed = false;
    }

    public void Dismiss()
    {
        if (!dismissalPrimed)
        {
            dismissalPrimed = true;
            dismissText.SetText("Sure?");
            return;
        }

        if (hero != null)
        {
            HeroManager.Instance.DismissHeroFromParty(hero);
        }
        else
        {
            Logging.Instance.Log("Hero component not found on the parent GameObject.", LoggingLevel.Info);
        }
    }
}
