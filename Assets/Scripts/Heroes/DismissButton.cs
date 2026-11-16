using UnityEngine;
using UnityEngine.UIElements;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

public class DismissButton : MonoBehaviour<HeroManager>
{
    HeroManager m_heroManager;

    Button dismissButton;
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
        dismissButton = ToolkitView.Mount(this, "DismissHero").Q<Button>("dismiss");
        dismissButton.clicked += Dismiss;
        dismissalPrimed = false;
    }

    public void Dismiss()
    {
        if (!dismissalPrimed)
        {
            dismissalPrimed = true;
            dismissButton.text = "Confirm dismiss";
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
