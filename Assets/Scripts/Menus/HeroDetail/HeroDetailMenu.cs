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
        SetHeroAttributes(hero.GetAttributes()); SetHeroStats(hero.GetCurrentStats()); SetAbilities(data.abilities);
    }

    void SetHeroAttributes(Attributes value)
    {
        attributes.Clear();
        Add(attributes, $"STR {value.Strength}", $"DEX {value.Dexterity}", $"INT {value.Intelligence}",
            $"FAI {value.Faith}", $"VIT {value.Vitality}", $"END {value.Endurance}",
            $"WIL {value.Willpower}", $"CON {value.Constitution}", $"LCK {value.Luck}");
    }

    void SetHeroStats(ActorStats value)
    {
        stats.Clear();
        Add(stats, $"Health: {value.s_MaximumHealth}", $"HP regen: {value.s_HealthRegeneration}/s",
            $"Stamina: {value.s_MaximumStamina}", $"SP regen: {value.s_StaminaRegeneration}/s",
            $"Damage: {value.s_AttackDamage * 100f}%", $"Speed: {value.s_AttackSpeed * 100f}%",
            $"Crit: {value.s_CriticalChance * 100f}%", $"Crit X: {value.s_CriticalDamageMultiplier * 100f}%",
            $"Dodge: {value.s_DodgeChance * 100f}%", $"Arcane: {value.s_ArcaneEfficiency * 100f}%",
            $"Miracles: {value.s_MiracleEfficiency * 100f}%", $"Alchemy: {value.s_AlchemyEfficiency * 100f}%",
            $"Physical DEF: {value.s_PhysicalResistance}%", $"Arcane DEF: {value.s_ArcaneResistance}%",
            $"Miracle DEF: {value.s_MiracleResistance}%", $"Curse Resist: {value.s_ResistanceCurse}%",
            $"Freeze Resist: {value.s_ResistanceFreeze}%", $"Poison Resist: {value.s_ResistancePoison}%",
            $"Bleed Resist: {value.s_ResistanceBleed}%", $"Discovery: {value.s_ItemDropChance * 100f}%");
    }

    void SetAbilities(List<Ability> values)
    {
        abilities.Clear();
        foreach (Ability ability in values)
        {
            VisualElement row = new VisualElement(); row.AddToClassList("hero-ability");
            VisualElement icon = new VisualElement(); icon.AddToClassList("ability-icon"); ToolkitView.SetSprite(icon, ability.icon);
            row.Add(icon); row.Add(new Label($"{ability.abilityName}\n{ability.damageType} {ability.BaseDamage}\n{ability.scalingAttribute}")); abilities.Add(row);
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
