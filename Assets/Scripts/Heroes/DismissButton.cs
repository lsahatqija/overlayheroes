using UnityEngine;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

public class DismissButton : MonoBehaviour<HeroManager>
{
    HeroManager m_heroManager;

    Hero hero;

    protected override void Init(HeroManager heroManager)
    {
        m_heroManager = heroManager;
    }

    void Start() => hero = GetComponentInParent<Hero>();

    public void Dismiss()
    {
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
