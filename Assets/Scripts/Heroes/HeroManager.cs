using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class HeroManager : MonoBehaviour
{
    #region Singleton
    public static HeroManager Instance;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    #endregion

    List<Hero> m_Party;

    [SerializeField] List<Transform> m_heroSlots;

    public void InitializeHeroManager()
    {
        EventBus.Subscribe(GameEvent.HeroRecruited, AddHeroToParty);
        EventBus.Subscribe(GameEvent.HeroDied, RemoveHeroFromParty);
    }

    public void AddHeroToParty(object parameter)
    {
        Hero _hero = parameter as Hero;
    }

    public void RemoveHeroFromParty(object parameter)
    {
        Hero _hero = parameter as Hero;
        if (m_Party.Contains(_hero))
            m_Party.Remove(_hero);
    }

    public List<Hero> GetHeroParty()
    {
        return m_Party;
    }
}
