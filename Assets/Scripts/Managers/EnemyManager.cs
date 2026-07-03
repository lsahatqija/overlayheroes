using NUnit.Framework;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Data.Common;
using Sisus.Init;

public class EnemyManager : MonoBehaviour<GameManager, GameSettings>
{
    List<Enemy> m_Enemies;
    Transform m_EnemyContainer;
    [SerializeField] List<Transform> enemySpawnSlots;

    [SerializeField] List<LevelSO> m_Levels;

    GameManager m_GameManager;
    GameSettings m_GameSettings;
    protected override void Init(GameManager gameManager, GameSettings gameSettings)
    {
        this.m_GameManager = gameManager;
        this.m_GameSettings = gameSettings;
    }

    private void Start()
    {
        // replace with a game manager that initializes all managers
        InitializeEnemyManager();

    }

    public void InitializeEnemyManager()
    {
        m_Enemies = new List<Enemy>();
        //EventBus.Subscribe(GameEvent.GameStarted, InitializeLevel);
        //EventBus.Subscribe(GameEvent.EnemyDefeated, RemoveEnemyFromParty);
        EventBus.Subscribe(GameEvent.EnemyDamaged, EnemyDamageReceived);
        EventBus.Subscribe(GameEvent.CharacterSizeChanged, ResizeEnemies);

        m_EnemyContainer = enemySpawnSlots[0].parent;
    }

    public void InitializeLevel(EnemyWave wave)
    {
        StartCoroutine(LevelProgressCountdown(wave));
    }

    IEnumerator LevelProgressCountdown(EnemyWave wave)
    {
        yield return new WaitForSeconds(5f);
        SpawnWave(wave);
    }

    public void SpawnWave(EnemyWave wave)
    {
        foreach (GameObject enemy in wave.m_Enemies)
        {
            AddEnemyToParty(enemy.gameObject);
        }

        EventBus.Publish(GameEvent.EnemyPartySpawned, m_Enemies);
    }

    public void AddEnemyToParty(object parameter)
    {
        if (m_Enemies.Count >= m_GameManager.maxHeroesInParty)
            return;
        if (m_Enemies == null)
            m_Enemies = new List<Enemy>();

        GameObject _enemyGameObject = Instantiate(parameter as GameObject, m_EnemyContainer);
        _enemyGameObject.transform.localScale = Vector3.one * m_GameSettings.gameSettings.CharacterSize;
        _enemyGameObject.TryGetComponent(out Enemy _enemy);

        if (_enemy == null)
            return;

        m_Enemies.Add(_enemy);
        OrderEnemies();
    }

    public void ResizeEnemies(object parameter)
    {
        foreach (Enemy hero in m_Enemies)
        {
            hero.transform.localScale = Vector3.one * m_GameSettings.gameSettings.CharacterSize;
        }
    }

    public void RemoveEnemyFromParty(object parameter)
    {
        Enemy _enemy = parameter as Enemy;

        StartCoroutine(RemoveEnemyFromParty(_enemy));
    }

    public IEnumerator RemoveEnemyFromParty(Enemy enemy)
    {
        yield return new WaitForSeconds(5f);

        if (m_Enemies.Contains(enemy))
        {
            m_Enemies.Remove(enemy);
            Destroy(enemy.gameObject);
        }

        if (m_Enemies.Count == 0)
        {
            //LevelManager.Instance.ProgressLevel();
            EventBus.Publish(GameEvent.EnemyPartyWiped, this);
        }
    }

    public List<Enemy> GetEnemyList()
    {
        return m_Enemies;
    }

    public Actor GetEnemyAtPosition(int index)
    {
        if (index < 0 || index >= m_Enemies.Count)
            return null;

        if (m_Enemies[index] != null)
            return m_Enemies[index];

        return null;
    }

    private void OrderEnemies()
    {
        Logging.Instance.Log("Ordering enemies");

        // order party by preferred position
        for (int i = 0; i < m_Enemies.Count; i++)
        {
            for (int j = 0; j < m_Enemies.Count - 1; j++)
            {
                if (m_Enemies[j].GetPreferredPosition() > m_Enemies[j + 1].GetPreferredPosition())
                {
                    Enemy temp = m_Enemies[j];
                    m_Enemies[j] = m_Enemies[j + 1];
                    m_Enemies[j + 1] = temp;
                }
            }
        }

        // set hero positions
        for (int i = 0; i < m_Enemies.Count; i++)
        {
            m_Enemies[i].transform.position = enemySpawnSlots[i].position;
        }
    }

    public void EnemyDamageReceived(object parameter)
    {
        DamageInfo damageInfo = parameter as DamageInfo;

        Enemy _enemy = damageInfo.Target as Enemy;
        if (m_Enemies.Contains(_enemy))
        {
            _enemy.TakeDamage(damageInfo);
        }
    }
}