using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine.EventSystems;

namespace OverlayHeroes.Runtime
{

public class Enemy : Actor
{
    [SerializeField] EnemyData m_enemyData;
    int m_enemyLevel;

    protected override void InitializeActorData()
    {
        if (m_enemyData == null || m_enemyData.enemyAttributes == null || m_enemyData.baseStats == null)
            throw new InvalidOperationException("Enemy data, attributes, or base stats are missing.");

        m_BaseAttributes = m_enemyData.enemyAttributes;
        m_BaseActorStats = m_enemyData.baseStats;

        m_enemyLevel = m_LevelManager.GetLevelsCompleted();
        Logging.Instance.Log($"Enemy {m_enemyData.name} initialized at level {m_enemyLevel}", LoggingLevel.Verbose);

        essenceValue = (int)(m_enemyData.essenceReward + Mathf.Pow(m_enemyLevel, essenceMultiplier));
        //m_enemyLevel = 1; // For testing purposes only, remove later
        UpdateStats(m_enemyLevel);
        InitializeAbilities(m_enemyData.abilities);
    }

    private void UpdateStats(int level)
    {
        m_CurrentAttributes = LevelUtils.LevelAttributesGeneric(m_BaseAttributes, level);
        ApplyBaseStats(LevelUtils.LevelActorStats(m_BaseActorStats, m_BaseAttributes, level));
    }

    public override void Deinitialize(object parameter)
    {
        base.Deinitialize(parameter);
    }

    protected override void Die(DamageInfo damage)
    {
        CombatEvents.EnemyDefeated.Publish(damage);

        m_EnemyManager.RemoveEnemyFromParty(this as object);

        base.Die(damage);
    }

    public int GetPreferredPosition()
    {
        return m_enemyData.positionPreference;
    }

    public EnemyData GetEnemyData()
    {
        return m_enemyData;
    }
}
}
