using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

public class Hero : Actor
{
    [SerializeField] HeroData m_heroData;

    public int requiredEssence { get; private set; }
    [Obsolete("Use requiredEssence.")]
    public int requiredXP => requiredEssence;
    int BaseEssence = 100;
    float EssenceGrowthFactor = 1.15f;

    public int currentPosition;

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

        currentLevel.Value = 1;
        requiredEssence = (int)(BaseEssence * Mathf.Pow(currentLevel.Value, EssenceGrowthFactor));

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


        SetQuipText(m_heroData.spawnQuip);
    }

    #region Leveling
    [ContextMenu("Level Up")]
    public bool LevelUp()
    {
        return m_GameManager.TryLevelUp(this);
    }

    internal void ApplyLevelUp()
    {
        SetActorSprite(ActorSpriteState.LevelUp);
        currentLevel.Value++;

        UpdateStats();

        EventBus.Publish(GameEvent.HeroLeveledUp, this);
        SetQuipText(m_heroData.levelupQuip);

    }

    public bool CanLevelUp => currentLevel.Value < int.MaxValue;

    [Obsolete("Use GameManager.TryLevelUp for an atomic validation and purchase.")]
    public bool LevelUpAvailable()
    {
        return CanLevelUp;
    }

    public void UpdateStats()
    {
        requiredEssence = (int)Mathf.Min(int.MaxValue, BaseEssence * Mathf.Pow(currentLevel.Value, EssenceGrowthFactor));

        Logging.Instance.Log($"Updating stats for {m_heroData.HeroClass.ToString()} to level {currentLevel.Value}", LoggingLevel.Verbose);
        m_CurrentAttributes = LevelUtils.LevelAttributes(m_BaseAttributes, currentLevel.Value - 1, m_heroData.PrimaryAttribute, m_heroData.SecondaryAttribute, m_heroData.TertiaryAttribute);
        m_CurrentActorStats = LevelUtils.LevelActorStats(m_BaseActorStats, m_CurrentAttributes, currentLevel.Value - 1);

        m_CurrentHealth.Value = m_CurrentActorStats.s_MaximumHealth;
        m_CurrentStamina.Value = m_CurrentActorStats.s_MaximumStamina;
        RebuildCombatantState();
    }
    #endregion

    public override void Die(object parameter)
    {
        base.Die(parameter);

        m_HeroManager.HeroDied(this);

        SetQuipText(m_heroData.deathQuip);
    }

    public override void Deinitialize(object parameter)
    {
    }

    public int GetPreferredPosition()
    {
        return m_heroData.positionPreference;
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
}
