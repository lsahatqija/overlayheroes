using UnityEngine;
using System.Collections.Generic;
using TMPro;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

public class Menu : MonoBehaviour<GameManager>
{
    public GameManager m_GameManager { get; private set; }

    protected bool m_menuOpen = false;

    protected Animator m_animator;

    protected virtual void Start()
    {
        TryGetComponent(out m_animator);
    }

    public virtual void ToggleMenu()
    {
        m_menuOpen = !m_menuOpen;
        m_animator.SetBool("Open", m_menuOpen);
    }

    protected override void Init(GameManager gameManager)
    {
        this.m_GameManager = gameManager;
    }
}
}
