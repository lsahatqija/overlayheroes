using NUnit.Framework;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Data.Common;

public class EnemyManager : MonoBehaviour
{
    List<Enemy> m_Enemies;
    [SerializeField] Transform enemySpawnTransform;

    List<LevelSO> m_Levels;


    public void InitializeEnemyManager()
    {
        EventBus.Subscribe(GameEvent.GameStarted, InitializeLevel);
        EventBus.Subscribe(GameEvent.EnemyDefeated, RemoveEnemyFromParty);
    }

    public void InitializeLevel(object parameter)
    {
        // TODO
        SpawnWave(m_Levels[0].Waves[0]);
        // this is a placeholder obviously
    }

    public void SpawnWave(EnemyWave wave)
    {
        foreach (Enemy enemy in wave.m_Enemies)
        {
            Enemy e = Instantiate(enemy, enemySpawnTransform.position, Quaternion.identity);
            AddEnemyToParty(e);
        }
    }

    public void AddEnemyToParty(object parameter)
    {
        Enemy _enemy = parameter as Enemy;
        m_Enemies.Add(_enemy);
    }

    public void RemoveEnemyFromParty(object parameter)
    {
        Enemy _enemy = parameter as Enemy;
        if (m_Enemies.Contains(_enemy))
            m_Enemies.Remove(_enemy);
    }
}