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

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        InitializeActor();
    }

    public override void InitializeActor()
    {
        base.InitializeActor();

        m_BaseAttributes = m_enemyData.enemyAttributes;
        m_BaseActorStats = m_enemyData.baseStats;

        InitializeStats();
        m_Abilities = m_enemyData.abilities;
        InitializeAbilities();

        foreach (var ability in m_Abilities)
        {
            ability.Initialize(this, m_HeroManager, m_EnemyManager);
        }

        m_IsAlive = true;

        EventBus.Subscribe(GameEvent.EnemyHealed, Heal);
        EventBus.Subscribe(GameEvent.EnemyDefeated, Deinitialize);

        m_enemyLevel = m_LevelManager.GetLevelsCompleted();
        Logging.Instance.Log($"Enemy {m_enemyData.name} initialized at level {m_enemyLevel}", LoggingLevel.Verbose);

        xpValue = (int)(m_enemyData.experienceReward + Mathf.Pow((m_enemyLevel), xpMultiplier));
        //m_enemyLevel = 1; // For testing purposes only, remove later
        UpdateStats(m_enemyLevel);
    }

    private void UpdateStats(int level)
    {
        m_CurrentAttributes = LevelUtils.LevelAttributesGeneric(m_BaseAttributes, level);
        m_CurrentActorStats = LevelUtils.LevelActorStats(m_BaseActorStats, m_BaseAttributes, level);
    }

    public override void Deinitialize(object parameter)
    {
        base.Deinitialize(parameter);
        EventBus.Unsubscribe(GameEvent.EnemyDamaged, TakeDamage);
        EventBus.Unsubscribe(GameEvent.EnemyHealed, Heal);
        EventBus.Unsubscribe(GameEvent.EnemyDefeated, Deinitialize);
    }

    public override void Die(object parameter)
    {
        if (!m_IsAlive) return;
        EventBus.Publish(GameEvent.EnemyDefeated, parameter);

        m_EnemyManager.RemoveEnemyFromParty(this as object);

        base.Die(parameter);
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
