using UnityEngine;
using NUnit.Framework;
using System.Collections.Generic;
using TMPro;
using Sisus.Init;

public class Menu : MonoBehaviour<GameManager, HeroManager, EnemyManager, LevelManager>
{
    public GameManager m_GameManager { get; private set; }
    public HeroManager m_HeroManager { get; private set; }
    public EnemyManager m_EnemyManager { get; private set; }
    public LevelManager m_LevelManager { get; private set; }

    protected bool m_menuOpen = false;

    protected Animator m_animator;

    //[SerializeField]

    protected virtual void Start()
    {
        TryGetComponent(out m_animator);
    }

    public virtual void ToggleMenu()
    {
        m_menuOpen = !m_menuOpen;
        m_animator.SetBool("Open", m_menuOpen);
    }

    protected override void Init(GameManager gameManager, HeroManager heroManager, EnemyManager enemyManager, LevelManager levelManager)
    {
        this.m_GameManager = gameManager;
        this.m_HeroManager = heroManager;
        this.m_EnemyManager = enemyManager;
        this.m_LevelManager = levelManager;
    }
}
