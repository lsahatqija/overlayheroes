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

    protected override void InitializeActorData(int initialLevel)
    {
        ApplySpawnLevel(initialLevel);
        m_BaseAttributes = m_enemyData.enemyAttributes;
        m_BaseActorStats = m_enemyData.baseStats;
        InitializeAbilities(m_enemyData.abilities);
    }

    internal void ApplySpawnLevel(int level)
    {
        var result = LevelingService.CalculateEnemy(m_enemyData, level, m_EnemyManager.Difficulty);
        m_CurrentAttributes = result.Attributes;
        EssenceReward = result.Reward;
        ApplyBaseStats(result.Stats);
        currentLevel.Value = level;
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
