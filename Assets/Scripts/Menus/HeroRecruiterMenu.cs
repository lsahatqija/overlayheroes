using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

public class HeroRecruiterMenu : Menu
{
    #region Singleton
    public static HeroRecruiterMenu Instance;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    #endregion

    [SerializeField] List<GameObject> m_heroPrefabs;

    public void RecruiteHero(int index)
    {
        if (index < 0 || index >= m_heroPrefabs.Count)
            return;
        //GameObject _hero = Instantiate(m_heroPrefabs[index]);
        EventBus.Publish(GameEvent.HeroRecruited, m_heroPrefabs[index]);
    }

    public void RecruitHero(GameObject hero)
    {
        Logging.Instance.Log($"Attempting to recruit");
        EventBus.Publish(GameEvent.HeroRecruited, hero);
    }
}
