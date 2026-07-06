using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using UnityEditor;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Sisus.Init;

public class Hero : Actor
{
    [SerializeField] HeroData m_heroData;

    [Range(1, 100)] int currentLevel;
    public int requiredXP { get; private set; }
    int BaseXP = 100;
    float XPGrowthFactor = 1.15f;

    public int currentPosition;

    Button levelUpButton;
    [SerializeField] TextMeshProUGUI levelText;
    [SerializeField] TextMeshProUGUI quipText;
    Coroutine quipCoroutine;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        InitializeActor();
    }

    public override void InitializeActor()
    {
        base.InitializeActor();

        currentLevel = 1;
        requiredXP = (int)(BaseXP * Mathf.Pow(currentLevel, XPGrowthFactor));

        m_BaseAttributes = m_heroData.heroAttributes;
        m_BaseActorStats = m_heroData.baseStats;

        InitializeStats();
        m_Abilities = m_heroData.abilities;
        InitializeAbilities();

        foreach (var ability in m_Abilities)
        {
            ability.Initialize(this, m_HeroManager, m_EnemyManager);
        }

        PreventOneShot = true;
        m_IsAlive = true;
        UpdateStats();

        // Subcribe to events here
        // EventBus.Subscribe(GameEvent.HeroDamaged, TakeDamage);
        EventBus.Subscribe(GameEvent.HeroHealed, Heal);
        EventBus.Subscribe(GameEvent.HeroDied, Deinitialize);

        levelUpButton = GetComponentInChildren<Button>();

        SetQuipText(m_heroData.spawnQuip);
    }

    #region Leveling
    [ContextMenu("Level Up")]
    public void LevelUp()
    {
        SetActorSprite(ActorSpriteState.LevelUp);
        currentLevel++;

        UpdateStats();

        EventBus.Publish(GameEvent.HeroLeveledUp, this);
        SetQuipText(m_heroData.levelupQuip);
    }

    public void UpdateStats()
    {
        requiredXP = (int)(BaseXP * Mathf.Pow(currentLevel, XPGrowthFactor));

        Logging.Instance.Log($"Updating stats for {m_heroData.HeroClass.ToString()} to level {currentLevel}", LoggingLevel.Verbose);
        m_CurrentAttributes = LevelUtils.LevelAttributes(m_BaseAttributes, currentLevel - 1, m_heroData.PrimaryAttribute, m_heroData.SecondaryAttribute, m_heroData.TertiaryAttribute);
        m_CurrentActorStats = LevelUtils.LevelActorStats(m_BaseActorStats, m_CurrentAttributes, currentLevel - 1);

        m_CurrentHealth = m_CurrentActorStats.s_MaximumHealth;
        m_CurrentStamina = m_CurrentActorStats.s_MaximumStamina;

        if (levelText != null)
            levelText.SetText($"Lv {currentLevel}");
    }
    #endregion

    public override void Die(object parameter)
    {
        base.Die(parameter);

        //EventBus.Publish(GameEvent.HeroDied, parameter);

        m_HeroManager.HeroDied(this);

        SetQuipText(m_heroData.deathQuip);
    }

    public override void Deinitialize(object parameter)
    {
        EventBus.Unsubscribe(GameEvent.HeroDamaged, TakeDamage);
        EventBus.Unsubscribe(GameEvent.HeroHealed, Heal);
        EventBus.Unsubscribe(GameEvent.HeroDied, Deinitialize);
    }

    public int GetPreferredPosition()
    {
        return m_heroData.positionPreference;
    }

    public void RequestLevelUp()
    {
        m_HeroManager.LevelUpHero(this);
    }

    public void ToggleLevelUpButton(float xpAvailable)
    {
        if (levelUpButton == null)
            return;

        if (xpAvailable >= requiredXP)
        {
            //levelUpButton.gameObject.SetActive(true);
            levelUpButton.interactable = true;
        }
        else
        {
            //levelUpButton.gameObject.SetActive(false);
            levelUpButton.interactable = false;
        }
    }

    public HeroData GetHeroData()
    {
        return m_heroData;
    }

    public void SetQuipText(List<string> quipSet)
    {
        if (quipText == null || quipSet.Count == 0)
            return;
        
        int randomIndex = UnityEngine.Random.Range(0, quipSet.Count);

        if (quipCoroutine != null)
            StopCoroutine(quipCoroutine);
        quipCoroutine = StartCoroutine(QuipRoutine(quipSet[randomIndex]));
    }

    IEnumerator QuipRoutine(string txt)
    {
        quipText.SetText(txt);
        yield return new WaitForSeconds(3f);
        quipText.SetText("");
    }
}