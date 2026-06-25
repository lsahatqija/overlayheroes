using UnityEngine;
using NUnit.Framework;
using System.Collections.Generic;
using TMPro;

public class Menu : MonoBehaviour
{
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
}
