using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class HeroRecruiter : MonoBehaviour
{
    #region Singleton
    public static HeroRecruiter Instance;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    #endregion

    [SerializeField] List<GameObject> m_heroPrefabs;

    bool m_menuOpen = false;

    Animator m_animator;

    private void Start()
    {
        TryGetComponent(out m_animator);
    }

    public void RecruiteHero(int index)
    {
        if (index < 0 || index >= m_heroPrefabs.Count)
            return;
        //GameObject _hero = Instantiate(m_heroPrefabs[index]);
        EventBus.Publish(GameEvent.HeroRecruited, m_heroPrefabs[index]);
    }

    public void ToggleMenu()
    {
        m_menuOpen = !m_menuOpen;
        m_animator.SetBool("Open", m_menuOpen);
    }
}
