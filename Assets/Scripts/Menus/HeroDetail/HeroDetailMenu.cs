using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OverlayHeroes.Runtime
{

public class HeroDetailMenu : Menu
{
    [SerializeField] List<GameObject> m_panels;

    #region BasicInfo
    [Header("Basic")]
    [SerializeField] Image heroPortrait;
    [SerializeField] Image heroCard;
    [SerializeField] TextMeshProUGUI heroClass;
    [SerializeField] TextMeshProUGUI heroName;
    [SerializeField] TextMeshProUGUI heroTitle;
    #endregion

    #region Attributes
    [Header("Attributes")]
    [SerializeField] TextMeshProUGUI strengthText;
    [SerializeField] TextMeshProUGUI dexterityText;
    [SerializeField] TextMeshProUGUI intelligenceText;
    [SerializeField] TextMeshProUGUI faithText;
    [SerializeField] TextMeshProUGUI vitalityText;
    [SerializeField] TextMeshProUGUI enduranceText;
    [SerializeField] TextMeshProUGUI willpowerText;
    [SerializeField] TextMeshProUGUI constitutionText;
    [SerializeField] TextMeshProUGUI luckText;
    #endregion

    #region Stats
    [Header("Stats")]
    [SerializeField] TextMeshProUGUI s_MaximumHealth;
    [SerializeField] TextMeshProUGUI s_HealthRegeneration;
    [SerializeField] TextMeshProUGUI s_AttackDamage;
    [SerializeField] TextMeshProUGUI s_AttackSpeed;
    [SerializeField] TextMeshProUGUI s_CriticalChance;
    [SerializeField] TextMeshProUGUI s_CriticalDamageMultiplier;
    [SerializeField] TextMeshProUGUI s_DodgeChance;
    [SerializeField] TextMeshProUGUI s_MagicEfficiency;
    [SerializeField] TextMeshProUGUI s_HealingEfficiency;
    [SerializeField] TextMeshProUGUI s_MaximumStamina;
    [SerializeField] TextMeshProUGUI s_StaminaRegeneration;
    [SerializeField] TextMeshProUGUI s_BuffDuration;
    [SerializeField] TextMeshProUGUI s_PhysicalDamageResistance;
    [SerializeField] TextMeshProUGUI s_ArcaneDamageResistance;
    [SerializeField] TextMeshProUGUI s_HolyDamageResistance;
    [SerializeField] TextMeshProUGUI s_ResistanceCurse;
    [SerializeField] TextMeshProUGUI s_ResistanceFreeze;
    [SerializeField] TextMeshProUGUI s_ResistancePoison;
    [SerializeField] TextMeshProUGUI s_ResistanceBleed;
    [SerializeField] TextMeshProUGUI s_ItemDropChance;
    #endregion

    #region Abilities
    [Header("Abilities")]
    [SerializeField] Transform abilitiesContainer;
    [SerializeField] GameObject abilityPrefab;
    List<GameObject> m_abilityObjects = new List<GameObject>();
    #endregion

    Hero displayedHero;

    protected override void Start()
    {
        base.Start();

        EventBus.Subscribe(GameEvent.HeroInspect, OpenHero);
        TogglePanels(false);
    }

    public void OpenHero(object parameter)
    {
        TogglePanels(true);
        Hero hero = parameter as Hero;

        Logging.Instance.Log($"Displaying {hero.GetHeroData().HeroClass.ToString()} data", LoggingLevel.Verbose);

        SetHeroInfo(hero);
        if (!m_menuOpen)
        {
            ToggleMenu();
            EventBus.Subscribe(GameEvent.HeroLeveledUp, OpenHeroLeveledUp);
        }
    }

    public void SetHeroInfo(Hero hero)
    {
        if (hero == null)
        {
            Logging.Instance.Log("Hero data is null, cannot set hero info.", LoggingLevel.Error);
            return;
        }

        displayedHero = hero;
        if (heroClass != null) heroClass.text = hero.GetHeroData().HeroClass.ToString();
        if (heroName != null) heroName.text = hero.GetHeroData().HeroName;
        if (heroTitle != null) heroTitle.text = hero.GetHeroData().HeroTitle;
        SetHeroImages(hero.GetHeroData());
        SetHeroAttributes(hero.GetAttributes());
        SetHeroStats(hero.GetCurrentStats());
        SetAbilities(hero.GetHeroData().abilities);
    }

    void SetHeroImages(HeroData heroData)
    {
        if (heroPortrait != null) heroPortrait.sprite = heroData.heroPortrait;
        if (heroCard != null) heroCard.sprite = heroData.heroCard;
    }

    void SetHeroAttributes(Attributes attributes)
    {
        if (strengthText != null) strengthText.text = $"STR {attributes.Strength.ToString()}";
        if (dexterityText != null) dexterityText.text = $"DEX {attributes.Dexterity.ToString()}";
        if (intelligenceText != null) intelligenceText.text = $"INT {attributes.Intelligence.ToString()}";
        if (faithText != null) faithText.text = $"FAI {attributes.Faith.ToString()}";
        if (vitalityText != null) vitalityText.text = $"VIT {attributes.Vitality.ToString()}";
        if (enduranceText != null) enduranceText.text = $"END {attributes.Endurance.ToString()}";
        if (willpowerText != null) willpowerText.text = $"WIL {attributes.Willpower.ToString()}";
        if (constitutionText != null) constitutionText.text = $"CON {attributes.Constitution.ToString()}";
        if (luckText != null) luckText.text = $"LCK {attributes.Luck.ToString()}";
    }

    void SetHeroStats(ActorStats heroStats)
    {
        if (s_MaximumHealth != null) s_MaximumHealth.text = $"Health: {heroStats.s_MaximumHealth}";
        if (s_HealthRegeneration != null) s_HealthRegeneration.text = $"HP regen: {heroStats.s_HealthRegeneration}/s";
        if (s_MaximumStamina != null) s_MaximumStamina.text = $"Stamina: {heroStats.s_MaximumStamina}";
        if (s_StaminaRegeneration != null) s_StaminaRegeneration.text = $"SP regen: {heroStats.s_StaminaRegeneration}/s";
        if (s_AttackDamage != null) s_AttackDamage.text = $"Damage: {heroStats.s_AttackDamage * 100f}%";
        if (s_AttackSpeed != null) s_AttackSpeed.text = $"Speed: {heroStats.s_AttackSpeed * 100f}%";
        if (s_CriticalChance != null) s_CriticalChance.text = $"Crit %: {heroStats.s_CriticalChance * 100f}%";
        if (s_CriticalDamageMultiplier != null) s_CriticalDamageMultiplier.text = $"Crit X: {heroStats.s_CriticalDamageMultiplier * 100f}%";
        if (s_DodgeChance != null) s_DodgeChance.text = $"Dodge: {heroStats.s_DodgeChance * 100f}%";
        if (s_MagicEfficiency != null) s_MagicEfficiency.text = $"Arcane: {heroStats.s_ArcaneEfficiency * 100f}%";
        if (s_HealingEfficiency != null) s_HealingEfficiency.text = $"Miracles: {heroStats.s_MiracleEfficiency * 100f}%";
        if (s_BuffDuration != null) s_BuffDuration.text = $"Alchemy: {heroStats.s_AlchemyEfficiency * 100f}%";
        if (s_PhysicalDamageResistance != null) s_PhysicalDamageResistance.text = $"Physical DEF: {heroStats.s_PhysicalResistance}%";
        if (s_ArcaneDamageResistance != null) s_ArcaneDamageResistance.text = $"Arcane DEF: {heroStats.s_ArcaneResistance}%";
        if (s_HolyDamageResistance != null) s_HolyDamageResistance.text = $"Miracle DEF: {heroStats.s_MiracleResistance}%";
        if (s_ResistanceCurse != null) s_ResistanceCurse.text = $"Curse Resist: {heroStats.s_ResistanceCurse}%";
        if (s_ResistanceFreeze != null) s_ResistanceFreeze.text = $"Freeze Resist: {heroStats.s_ResistanceFreeze}%";
        if (s_ResistancePoison != null) s_ResistancePoison.text = $"Poison Resist: {heroStats.s_ResistancePoison}%";
        if (s_ResistanceBleed != null) s_ResistanceBleed.text = $"Bleed Resist: {heroStats.s_ResistanceBleed}%";
        if (s_ItemDropChance != null) s_ItemDropChance.text = $"Discovery: {heroStats.s_ItemDropChance * 100f}%";
    }

    void SetAbilities(List<Ability> abilities)
    {
        foreach (GameObject obj in m_abilityObjects)
        {
            Destroy(obj);
        }
        m_abilityObjects.Clear();

        if (abilityPrefab == null || abilitiesContainer == null)
        {
            Logging.Instance.Log("Ability prefab or container is not set.", LoggingLevel.Error);
            return;
        }

        foreach (Ability A in abilities)
        {
            GameObject abilityObj = Instantiate(abilityPrefab, abilitiesContainer);
            HeroDetailAbility abilityUI = abilityObj.GetComponent<HeroDetailAbility>();
            if (abilityUI != null)
            {
                abilityUI.SetAbility(A);
            }
            m_abilityObjects.Add(abilityObj);
        }
    }

    void OpenHeroLeveledUp(object parameter)
    {
        Hero hero = parameter as Hero;
        if (hero == null)
        {
            Logging.Instance.Log("Hero data is null, cannot update hero info.", LoggingLevel.Error);
            return;
        }

        if (hero != displayedHero)
        {
            Logging.Instance.Log("Leveled up hero is not the currently displayed hero, no update needed.", LoggingLevel.Verbose);
            return;
        }

        SetHeroAttributes(hero.GetAttributes());
        SetHeroStats(hero.GetCurrentStats());
    }

    void TogglePanels(bool show)
    {
        foreach (var panel in m_panels)
        {
            panel.SetActive(show);
        }
    }

    public override void ToggleMenu()
    {
        base.ToggleMenu();
        if (!m_menuOpen)
        {
            TogglePanels(false);
            EventBus.Unsubscribe(GameEvent.HeroLeveledUp, OpenHeroLeveledUp);
        }
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe(GameEvent.HeroInspect, OpenHero);
        EventBus.Unsubscribe(GameEvent.HeroLeveledUp, OpenHeroLeveledUp);
    }
}
}
