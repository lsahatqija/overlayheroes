using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

public class DismissButton : MonoBehaviour<HeroManager>, IPointerEnterHandler, IPointerExitHandler
{
    HeroManager m_heroManager;

    [SerializeField] TextMeshProUGUI dismissText;
    Hero hero;
    bool dismissalPrimed;

    protected override void Init(HeroManager heroManager)
    {
        m_heroManager = heroManager;
    }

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
            m_heroManager.DismissHeroFromParty(hero);
        }
        else
        {
            Logging.Instance.Log("Hero component not found on the parent GameObject.", LoggingLevel.Info);
        }
    }
}
}
