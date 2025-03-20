using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class HeroManager : MonoBehaviour
{
    List<Hero> m_Party;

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


}
