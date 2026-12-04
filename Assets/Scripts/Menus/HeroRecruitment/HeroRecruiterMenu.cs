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
    Button loadGame;
    Label loadError;
    IDisposable gameStateSubscription;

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
        ToolkitView.SetDrawerOpen(m_root.Q("drawer"), m_menuOpen);
        recruitList = m_root.Q("recruitList");
        loadGame = m_root.Q<Button>("loadGame");
        loadError = m_root.Q<Label>("loadError");
        loadGame.clicked += LoadGame;
        gameStateSubscription = RuntimeEvents.GameStateChanged.Subscribe(_ => RefreshLoadGame());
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

    void OnDestroy() => gameStateSubscription?.Dispose();

    public override void ToggleMenu()
    {
        base.ToggleMenu();
        RefreshLoadGame();
    }

    void RefreshLoadGame()
    {
        bool canLoad = m_GameManager?.CanLoadGame == true;
        ToolkitView.SetVisible(loadGame, canLoad);
        if (m_root?.Q<Label>("recruitPrompt") is Label prompt)
            prompt.text = canLoad ? "RECRUIT TO REPLACE SAVE" : "CLICK TO RECRUIT";
        ToolkitView.SetVisible(loadError, false);
    }

    void LoadGame()
    {
        if (m_GameManager.TryLoadGame())
            RefreshLoadGame();
        else
            ToolkitView.SetVisible(loadError, true);
    }

    RecruitList InitializeRecruits()
    {
        return RuntimeAssets.Catalog?.recruits;
    }

    private void PopulateHeroList()
    {
        if (m_recruitList == null)
            m_recruitList = InitializeRecruits();
        if (m_recruitList == null)
        {
            Debug.LogError("RecruitList is missing from the runtime content catalog.", this);
            return;
        }

        m_HeroManager.RecruitCatalog = m_recruitList;
        foreach (GameObject pf in m_recruitList.HeroPrefabs)
        {
            if (!pf.TryGetComponent(out Hero hero)) continue;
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
