using UnityEngine;
using UnityEngine.UIElements;
using System;

namespace OverlayHeroes.Runtime
{
public class HeroDetailMenu : Menu
{
    Hero displayedHero;
    ActorDetailStats detailStats;
    Label heroClass, heroName, heroTitle;
    VisualElement detailBook, heroPortrait, attributes, stats, abilities;
    IDisposable inspectSubscription, leveledUpSubscription;

    protected override void Start()
    {
        base.Start();
        m_root = ToolkitView.Mount(this, "HeroDetail", 50f).Q("root");
        detailBook = m_root.Q("detailBook");
        heroClass = m_root.Q<Label>("heroClass"); heroName = m_root.Q<Label>("heroName");
        heroTitle = m_root.Q<Label>("heroTitle"); heroPortrait = m_root.Q("heroPortrait");
        attributes = m_root.Q("attributes"); stats = m_root.Q("stats"); abilities = m_root.Q("abilities");
        detailStats = new ActorDetailStats(attributes, stats);
        ActorDetailDisplay.BindTabs(m_root);
        m_root.Q<Button>("closeButton").clicked += ToggleMenu;
        inspectSubscription = RuntimeEvents.HeroInspect.Subscribe(OpenHero);
        ToolkitView.SetOpen(m_root, false);
        ToolkitView.SetHierarchyPicking(detailBook, false);
        m_root.pickingMode = PickingMode.Ignore;
    }

    public void OpenHero(Hero hero)
    {
        if (hero == null) return;
        SetHeroInfo(hero);
        if (!m_menuOpen) { ToggleMenu(); leveledUpSubscription = RuntimeEvents.HeroLeveledUp.Subscribe(OpenHeroLeveledUp); }
    }

    public void SetHeroInfo(Hero hero)
    {
        if (hero == null) return;
        displayedHero = hero;
        HeroData data = hero.GetHeroData();
        heroClass.text = data.HeroClass.ToString(); heroName.text = data.HeroName; heroTitle.text = data.HeroTitle;
        Sprite fallback = hero.GetComponentInChildren<SpriteRenderer>()?.sprite;
        ToolkitView.SetSprite(heroPortrait, data.detailArt != null ? data.detailArt : fallback);
        if (hero.CombatantState == null)
        {
            var starting = LevelingService.CalculateHero(data, 1);
            StatDisplay.ShowAttributes(attributes, starting.Attributes);
            StatDisplay.ShowStats(stats, hero.GetStatsSnapshot(CombatantStateFactory.ToCombatStats(starting.Stats), starting.Stats));
        }
        else
        {
            detailStats.Refresh(hero, force: true);
        }
        ActorDetailDisplay.ShowAbilities(abilities, data.abilities);
    }

    void LateUpdate()
    {
        if (m_menuOpen && displayedHero != null)
            detailStats.Refresh(displayedHero);
    }

    void OpenHeroLeveledUp(Hero hero)
    {
        if (hero == displayedHero) detailStats.Refresh(hero, force: true);
    }

    public override void ToggleMenu()
    {
        base.ToggleMenu();
        ToolkitView.SetHierarchyPicking(detailBook, m_menuOpen);
        m_root.pickingMode = PickingMode.Ignore;
        if (!m_menuOpen) { leveledUpSubscription?.Dispose(); leveledUpSubscription = null; }
    }

    void OnDestroy()
    {
        inspectSubscription?.Dispose();
        leveledUpSubscription?.Dispose();
    }
}
}
