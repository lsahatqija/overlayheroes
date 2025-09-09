using UnityEngine;
using NUnit.Framework;
using System.Collections.Generic;

public class Menu : MonoBehaviour
{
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
}
