using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{

public class HeroRecruiterMenu : Menu
{

    //List<GameObject> m_heroPrefabs;
    [SerializeField] RecruitList m_recruitList;

    VisualElement recruitList;
    Button loadGame;
    Label loadError;
    IDisposable gameStateSubscription;
    HeroManager roster;
    readonly List<(VisualElement card, HeroClass heroClass)> recruitCards = new();

    internal bool HasStartupView => recruitList?.panel != null && loadGame != null;
    internal RecruitList RecruitCatalog => m_recruitList != null ? m_recruitList : RuntimeAssets.Catalog?.recruits;

    protected override void Start()
    {
        base.Start();
        m_root = ToolkitView.Mount(this, "RecruitMenu").Q("root");
        ToolkitView.SetDrawerOpen(m_root.Q("drawer"), m_menuOpen);
        recruitList = m_root.Q("recruitList");
        loadGame = m_root.Q<Button>("loadGame");
        loadError = m_root.Q<Label>("loadError");
        loadGame.clicked += LoadGame;
        gameStateSubscription = RuntimeEvents.GameStateChanged.Subscribe(_ =>
        {
            if (m_recruitList == null)
                PopulateHeroList();
            RefreshLoadGame();
        });
        m_root.Q<Button>("toggleButton").clicked += ToggleMenu;
        if (FindFirstObjectByType<HeroDetailMenu>() == null)
        {
            GameObject detailObject = new GameObject("HeroDetailView");
            detailObject.transform.SetParent(transform, false);
            detailObject.AddComponent<HeroDetailMenu>();
        }
        PopulateHeroList();
        RefreshLoadGame();
    }

    void OnDestroy()
    {
        gameStateSubscription?.Dispose();
        if (roster != null)
            roster.RosterChanged -= RefreshRecruitCards;
    }

    public override void ToggleMenu()
    {
        base.ToggleMenu();
        RefreshLoadGame();
    }

    void RefreshLoadGame()
    {
        bool canLoad = m_GameManager?.CanLoadGame == true;
        ToolkitView.SetVisible(loadGame, canLoad);
        recruitList.SetEnabled(m_GameManager?.StartupReady == true);
        HeroManager heroes = m_GameManager?.Heroes;
        if (heroes != roster)
        {
            if (roster != null)
                roster.RosterChanged -= RefreshRecruitCards;
            roster = heroes;
            if (roster != null)
                roster.RosterChanged += RefreshRecruitCards;
        }
        RefreshRecruitCards();
        if (m_root?.Q<Label>("recruitPrompt") is Label prompt)
            prompt.text = canLoad ? "RECRUIT TO REPLACE SAVE" : "CLICK TO RECRUIT";
        ToolkitView.SetVisible(loadError, false);
    }

    void RefreshRecruitCards()
    {
        bool startsNewParty = m_GameManager?.ActiveMode?.StartsNewPartyOnRecruit == true;
        foreach (var (card, heroClass) in recruitCards)
            card.SetEnabled(startsNewParty || roster?.HasRecruited(heroClass) != true);
    }

    void LoadGame()
    {
        if (m_GameManager.TryLoadGame())
            RefreshLoadGame();
        else
            ToolkitView.SetVisible(loadError, true);
    }

    private void PopulateHeroList()
    {
        m_recruitList = RecruitCatalog;
        if (m_recruitList == null)
            return;


        foreach (GameObject pf in m_recruitList.HeroPrefabs)
        {
            if (pf == null || !pf.TryGetComponent(out Hero hero) || hero.GetHeroData() == null) continue;
            HeroData data = hero.GetHeroData();
            VisualElement card = new VisualElement();
            card.AddToClassList("recruit-card");
            VisualElement portraitFrame = new VisualElement();
            portraitFrame.AddToClassList("list-portrait-frame");
            VisualElement portrait = new VisualElement();
            portrait.AddToClassList("list-portrait");
            ToolkitView.SetSprite(portrait, data.heroPortrait);
            portraitFrame.Add(portrait);
            card.Add(portraitFrame);
            Label name = new Label(data.HeroClass.ToString());
            name.AddToClassList("list-name");
            card.Add(name);
            card.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (evt.button == 1)
                    RuntimeEvents.HeroInspect.Publish(hero);
                else if (evt.button == 0)
                    RecruitHero(pf);
            });
            recruitList.Add(card);
            recruitCards.Add((card, data.HeroClass));
        }
    }

    public void RecruiteHero(int index)
    {
        if (m_recruitList == null || index < 0 || index >= m_recruitList.HeroPrefabs.Count)
            return;
        
        RecruitHero(m_recruitList.HeroPrefabs[index]);
    }

    public void RecruitHero(GameObject hero)
    {
        if (m_GameManager?.StartupReady != true || hero == null)
            return;

        Logging.Instance.Log($"Attempting to recruit {hero.name}");
        
        m_GameManager.Heroes.AddHeroToParty(hero);
    }
}
}
