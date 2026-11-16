using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

public class HeroRecruiterMenu : Menu, IInitializable<GameManager, HeroManager, LevelManager>
{
    HeroManager m_HeroManager;
    LevelManager m_LevelManager;

    //List<GameObject> m_heroPrefabs;
    [SerializeField] RecruitList m_recruitList;

    VisualElement recruitList;

    public void Init(GameManager gameManager, HeroManager heroManager, LevelManager levelManager)
    {
        Init(gameManager);
        m_HeroManager = heroManager;
        m_LevelManager = levelManager;
    }

    protected override bool Init(Context context) => InitArgs.TryGet<HeroRecruiterMenu, GameManager, HeroManager, LevelManager>(this);

    protected override void Start()
    {
        base.Start();
        m_root = ToolkitView.Mount(this, "RecruitMenu").Q("root");
        ToolkitView.SetVisible(m_root, m_menuOpen);
        recruitList = m_root.Q("recruitList");
        m_root.Q<Button>("closeButton").clicked += ToggleMenu;
        PopulateHeroList();
    }

    RecruitList InitializeRecruits()
    {
        GameObject[] recruits = Resources.LoadAll<GameObject>("Prefabs/Heroes/FinalHeroes");

        RecruitList recruitList = ScriptableObject.CreateInstance<RecruitList>();
        foreach (GameObject recruit in recruits)
        {
            recruitList.AddHeroPrefab(recruit);
        }

        return recruitList;
    }

    private void PopulateHeroList()
    {
        if (m_recruitList == null)
            m_recruitList = InitializeRecruits();

        foreach (GameObject pf in m_recruitList.HeroPrefabs)
        {
            if (!pf.TryGetComponent(out Hero hero)) continue;
            HeroData data = hero.GetHeroData();
            VisualElement card = new VisualElement();
            card.AddToClassList("card");
            VisualElement portrait = new VisualElement();
            portrait.AddToClassList("portrait");
            ToolkitView.SetSprite(portrait, data.heroPortrait);
            card.Add(portrait);
            card.Add(new Label(data.HeroClass.ToString()));
            Button recruit = new Button(() => RecruitHero(pf)) { text = "Recruit" };
            recruit.AddToClassList("button");
            card.Add(recruit);
            card.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (evt.button == 1) EventBus.Publish(GameEvent.HeroInspect, hero);
            });
            recruitList.Add(card);
        }
    }

    public void RecruiteHero(int index)
    {
        if (index < 0 || index >= m_recruitList.HeroPrefabs.Count)
            return;
        
        m_HeroManager.AddHeroToParty(m_recruitList.HeroPrefabs[index]);
    }

    public void RecruitHero(GameObject hero)
    {
        Logging.Instance.Log($"Attempting to recruit {hero.name}");
        
        m_HeroManager.AddHeroToParty(hero);
    }
}
}
