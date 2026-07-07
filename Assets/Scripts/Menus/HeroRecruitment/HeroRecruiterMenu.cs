using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;
using Sisus.Init;

public class HeroRecruiterMenu : Menu, IInitializable<GameManager, HeroManager, LevelManager>
{
    HeroManager m_HeroManager;
    LevelManager m_LevelManager;

    //List<GameObject> m_heroPrefabs;
    [SerializeField] RecruitList m_recruitList;

    [SerializeField] GameObject heroRecruiterPrefab;
    [SerializeField] Transform heroRecruiterHolder;

    public void Init(GameManager gameManager, HeroManager heroManager, LevelManager levelManager)
    {
        Init(gameManager);
        m_HeroManager = heroManager;
        m_LevelManager = levelManager;
    }

    protected override bool Init(Context context) => InitArgs.TryGet<HeroRecruiterMenu, GameManager, HeroManager, LevelManager>(this);

    protected override void Start()
    {
        base.Start();

        //InitializeRecruits();
        PopulateHeroList();
    }

    RecruitList InitializeRecruits()
    {
        GameObject[] recruits = Resources.LoadAll<GameObject>("Prefabs/Heroes/FinalHeroes");
        /*m_heroPrefabs = new List<GameObject>();
        foreach (GameObject recruit in recruits)
        {
            m_heroPrefabs.Add(recruit);
        }*/

        RecruitList recruitList = ScriptableObject.CreateInstance<RecruitList>();
        foreach (GameObject recruit in recruits)
        {
            recruitList.AddHeroPrefab(recruit);
        }

        return recruitList;
    }

    private void PopulateHeroList()
    {
        if (m_recruitList == null)
            m_recruitList = InitializeRecruits();

        foreach (GameObject pf in m_recruitList.HeroPrefabs)
        {
            GameObject hrgo = Instantiate(heroRecruiterPrefab, heroRecruiterHolder);
            hrgo.TryGetComponent(out HeroRecruitButton hr);
            if (hr != null)
                hr.AssignHeroPrefab(pf);
        }
    }

    public void RecruiteHero(int index)
    {
        if (index < 0 || index >= m_recruitList.HeroPrefabs.Count)
            return;
        
        m_HeroManager.AddHeroToParty(m_recruitList.HeroPrefabs[index]);
    }

    public void RecruitHero(GameObject hero)
    {
        Logging.Instance.Log($"Attempting to recruit {hero.name}");
        
        m_HeroManager.AddHeroToParty(hero);
    }
}
