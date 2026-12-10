using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using System;

namespace OverlayHeroes.Runtime
{
public class HeroDetailMenu : Menu
{
    Hero displayedHero;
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
            SetHeroAttributes(starting.Attributes);
            SetHeroStats(hero.GetStatsSnapshot(CombatantStateFactory.ToCombatStats(starting.Stats), starting.Stats));
        }
        else
        {
            SetHeroAttributes(hero.GetAttributes());
            SetHeroStats(hero.GetCurrentStats());
        }
        SetAbilities(data.abilities);
    }

    void SetHeroAttributes(Attributes value) => StatDisplay.ShowAttributes(attributes, value);

    void SetHeroStats(ActorStats value) => StatDisplay.ShowStats(stats, value);

        void SetAbilities(List<Ability> values)
    {
        abilities.Clear();
        foreach (Ability ability in values)
        {
            VisualElement row = new VisualElement(); row.AddToClassList("hero-ability");
            VisualElement icon = new VisualElement(); icon.AddToClassList("ability-icon"); ToolkitView.SetSprite(icon, ability.icon);
            string effect = ability.damage.enabled ? $"{ability.damage.type} {ability.damage.amount}"
                : ability.healing.enabled ? $"Heal {ability.healing.amount}" : ability.status.type.ToString();
            if (ability.timedModifiers.enabled)
            {
                string modifiers = ability.timedModifiers.Describe();
                effect = ability.damage.enabled || ability.healing.enabled ? $"{effect}\n{modifiers}" : modifiers;
            }
            row.Add(icon);
            bool scalesWithAttribute = ability.scalingAttribute != AttributeList.None && ability.scalingRank != AbilityScalingRank.None;
            string scaling = ability.timedModifiers.enabled && !ability.damage.enabled && !ability.healing.enabled
                ? "" : $"\n{ability.power} Power{(scalesWithAttribute ? $" + {ability.scalingAttribute} ({ability.scalingRank})" : "")}";
            row.Add(new Label($"{ability.abilityName}\n{effect}{scaling}"));
            abilities.Add(row);
        }
    }

    static void Add(VisualElement parent, params string[] values)
    {
        foreach (string value in values) { Label label = new Label(value); label.AddToClassList("stat"); parent.Add(label); }
    }

    void OpenHeroLeveledUp(Hero hero)
    {
        if (hero == displayedHero) { SetHeroAttributes(hero.GetAttributes()); SetHeroStats(hero.GetCurrentStats()); }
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
