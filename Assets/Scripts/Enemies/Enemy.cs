using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using UnityEditor;
using UnityEngine.EventSystems;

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

        m_Abilities = m_enemyData.abilities;
        InitializeAbilities();

        foreach (var ability in m_Abilities)
        {
            ability.Initialize(this);
        }

        m_IsAlive = true;

        //EventBus.Subscribe(GameEvent.EnemyDamaged, TakeDamage);
        EventBus.Subscribe(GameEvent.EnemyHealed, Heal);
        EventBus.Subscribe(GameEvent.EnemyDefeated, Deinitialize);

        m_enemyLevel = LevelManager.Instance.GetTotalCurrentLevel();
        Logging.Instance.Log($"Enemy {m_enemyData.name} initialized at level {m_enemyLevel}", LoggingLevel.Verbose);

        xpValue = (int)(xpValue + Mathf.Pow((m_enemyLevel), xpMultiplier));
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
