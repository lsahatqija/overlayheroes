using UnityEngine;
using Sisus.Init;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{

public class Menu : MonoBehaviour<GameManager>
{
    public GameManager m_GameManager { get; private set; }

    protected bool m_menuOpen = false;

    protected Animator m_animator;
    protected VisualElement m_root;

    protected virtual void Start()
    {
        TryGetComponent(out m_animator);
    }

    public virtual void ToggleMenu()
    {
        m_menuOpen = !m_menuOpen;
        if (m_animator != null)
            m_animator.SetBool("Open", m_menuOpen);
        VisualElement drawer = m_root?.Q("drawer") ?? m_root;
        ToolkitView.SetDrawerOpen(drawer, m_menuOpen);
    }

    public void CloseMenu()
    {
        if (m_menuOpen)
            ToggleMenu();
    }

    protected override void Init(GameManager gameManager)
    {
        this.m_GameManager = gameManager;
    }
}
}
