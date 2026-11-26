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
    int BaseEssence = 100;
    float EssenceGrowthFactor = 1.15f;

    public int currentPosition;

    [SerializeField] TextMeshProUGUI quipText;
    Coroutine quipCoroutine;

    protected override void InitializeActorData()
    {
        if (m_heroData == null || m_heroData.heroAttributes == null || m_heroData.baseStats == null)
            throw new InvalidOperationException("Hero data, attributes, or base stats are missing.");

        currentLevel.Value = 1;
        requiredEssence = (int)(BaseEssence * Mathf.Pow(currentLevel.Value, EssenceGrowthFactor));

        m_BaseAttributes = m_heroData.heroAttributes;
        m_BaseActorStats = m_heroData.baseStats;

        PreventOneShot = true;
        UpdateStats();
        InitializeAbilities(m_heroData.abilities);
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

        RuntimeEvents.HeroLeveledUp.Publish(this);
        SetQuipText(m_heroData.levelupQuip);

    }

    public bool CanLevelUp => currentLevel.Value < int.MaxValue;

    public void UpdateStats()
    {
        requiredEssence = (int)Mathf.Min(int.MaxValue, BaseEssence * Mathf.Pow(currentLevel.Value, EssenceGrowthFactor));

        Logging.Instance.Log($"Updating stats for {m_heroData.HeroClass.ToString()} to level {currentLevel.Value}", LoggingLevel.Verbose);
        m_CurrentAttributes = LevelUtils.LevelAttributes(m_BaseAttributes, currentLevel.Value - 1, m_heroData.PrimaryAttribute, m_heroData.SecondaryAttribute, m_heroData.TertiaryAttribute);
        ApplyBaseStats(LevelUtils.LevelActorStats(m_BaseActorStats, m_CurrentAttributes, currentLevel.Value - 1));
    }
    #endregion

    protected override void Die(DamageInfo damage)
    {
        base.Die(damage);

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
        if (quipText == null || quipSet == null || quipSet.Count == 0)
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
