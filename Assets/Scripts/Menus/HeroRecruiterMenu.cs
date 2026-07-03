using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

public class HeroRecruiterMenu : Menu
{
    List<GameObject> m_heroPrefabs;

    [SerializeField] GameObject heroRecruiterPrefab;
    [SerializeField] Transform heroRecruiterHolder;

    protected override void Start()
    {
        base.Start();

        InitializeRecruits();
        PopulateHeroList();
    }

    void InitializeRecruits()
    {
        GameObject[] recruits = Resources.LoadAll<GameObject>("Prefabs/Heroes/FinalHeroes");
        m_heroPrefabs = new List<GameObject>();
        foreach (GameObject recruit in recruits)
        {
            m_heroPrefabs.Add(recruit);
        }
    }

    private void PopulateHeroList()
    {
        foreach (GameObject pf in m_heroPrefabs)
        {
            GameObject hrgo = Instantiate(heroRecruiterPrefab, heroRecruiterHolder);
            hrgo.TryGetComponent(out HeroRecruitButton hr);
            if (hr != null)
                hr.AssignHeroPrefab(pf);
        }
    }

    public void RecruiteHero(int index)
    {
        if (index < 0 || index >= m_heroPrefabs.Count)
            return;
        
        //EventBus.Publish(GameEvent.HeroRecruited, m_heroPrefabs[index]);
        m_HeroManager.AddHeroToParty(m_heroPrefabs[index]);
    }

    public void RecruitHero(GameObject hero)
    {
        Logging.Instance.Log($"Attempting to recruit ${hero.name}");
        //EventBus.Publish(GameEvent.HeroRecruited, hero);
        m_HeroManager.AddHeroToParty(hero);
    }
}
