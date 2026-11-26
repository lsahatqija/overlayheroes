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

        m_Abilities = m_enemyData.abilities;
        InitializeAbilities();

        foreach (var ability in m_Abilities)
        {
            ability.Initialize(this, m_HeroManager, m_EnemyManager);
        }



        m_enemyLevel = m_LevelManager.GetLevelsCompleted();
        Logging.Instance.Log($"Enemy {m_enemyData.name} initialized at level {m_enemyLevel}", LoggingLevel.Verbose);

        essenceValue = (int)(m_enemyData.essenceReward + Mathf.Pow(m_enemyLevel, essenceMultiplier));
        //m_enemyLevel = 1; // For testing purposes only, remove later
        UpdateStats(m_enemyLevel);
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
