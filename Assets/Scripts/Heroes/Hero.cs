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

    public System.Numerics.BigInteger requiredEssence { get; private set; }
    internal bool LevelingInProgress { get; set; }

    public int currentPosition;

    [SerializeField] TextMeshProUGUI quipText;
    Coroutine quipCoroutine;

    protected override void InitializeActorData(int initialLevel, int? enemyScalingLevel)
    {
        var result = LevelingService.CalculateHero(m_heroData, initialLevel);

        m_BaseAttributes = m_heroData.heroAttributes;
        m_BaseActorStats = m_heroData.baseStats;

        PreventOneShot = true;
        requiredEssence = result.NextCost;
        m_CurrentAttributes = result.Attributes;
        ApplyBaseStats(result.Stats);
        currentLevel.Value = initialLevel;
        InitializeAbilities(m_heroData.abilities);
        SetQuipText(m_heroData.spawnQuip);
    }

    #region Leveling
    [ContextMenu("Level Up")]
    public bool LevelUp()
    {
        return m_GameManager.TryLevelUp(this);
    }

    internal void ApplyLevelUp(int level, Attributes attributes, ActorStats stats, System.Numerics.BigInteger nextCost)
    {
        m_CurrentAttributes = attributes;
        requiredEssence = nextCost;
        ApplyLevelUpStats(stats);
        currentLevel.SetWithoutNotify(level);
    }

    internal void NotifyLevelUp()
    {
        currentLevel.NotifyCommittedValue();
        NotifyLevelUpResources();
        try
        {
            RuntimeEvents.HeroLeveledUp.Publish(this);
            if (IsAlive && isActiveAndEnabled && m_HeroManager.GetHeroParty()?.Contains(this) == true)
            {
                if (!m_Busy)
                    SetActorSprite(ActorSpriteState.LevelUp);
                SetQuipText(m_heroData.levelupQuip);
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
        }
    }

    public bool CanLevelUp => LevelingService.CanLevel(this);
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
