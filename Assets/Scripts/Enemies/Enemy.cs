using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using UnityEditor;
using UnityEngine.EventSystems;

public class Enemy : Actor
{
    [SerializeField] EnemyData m_enemyData;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        InitializeActor();
    }

    public override void InitializeActor()
    {
        base.InitializeActor();

        m_CurrentHealth = m_CurrentActorStats.s_MaximumHealth;
        m_CurrentStamina = m_CurrentActorStats.s_MaximumStamina;

        m_Abilities = m_enemyData.abilities;
        foreach (var ability in m_Abilities)
        {
            ability.Initialize(this);
        }

        m_IsAlive = true;

        //EventBus.Subscribe(GameEvent.EnemyDamaged, TakeDamage);
        EventBus.Subscribe(GameEvent.EnemyHealed, Heal);
        EventBus.Subscribe(GameEvent.EnemyDefeated, Deinitialize);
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
        base.Die(parameter);

        EventBus.Publish(GameEvent.EnemyDefeated, this);
    }

    public int GetPreferredPosition()
    {
        return m_enemyData.positionPreference;
    }
}
