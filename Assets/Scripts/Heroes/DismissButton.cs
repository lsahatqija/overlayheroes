using UnityEngine;
using UnityEngine.UIElements;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

public class DismissButton : MonoBehaviour<HeroManager>
{
    HeroManager m_heroManager;

    Button dismissButton;
    VisualElement confirmation;
    Hero hero;
    VisualElement root;

    protected override void Init(HeroManager heroManager)
    {
        m_heroManager = heroManager;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        hero = GetComponentInParent<Hero>();
        root = ToolkitView.Mount(this, "DismissHero", 11f).Q("root");
        dismissButton = root.Q<Button>("dismiss");
        confirmation = root.Q("dismissConfirmation");
        dismissButton.clicked += () => ToolkitView.SetVisible(confirmation, true);
        root.Q<Button>("cancelDismiss").clicked += () => ToolkitView.SetVisible(confirmation, false);
        root.Q<Button>("confirmDismiss").clicked += Dismiss;
    }

    void LateUpdate()
    {
        if (hero != null) ToolkitView.PositionAtWorld(root, hero.transform.position, new Vector2(42f, 82f));
    }

    public void Dismiss()
    {
        if (hero != null)
        {
            ToolkitView.SetVisible(confirmation, false);
            m_heroManager.DismissHeroFromParty(hero);
        }
        else
        {
            Logging.Instance.Log("Hero component not found on the parent GameObject.", LoggingLevel.Info);
        }
    }
}
}
