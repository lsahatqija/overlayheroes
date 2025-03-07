using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class HeroManager : MonoBehaviour
{
    List<Hero> m_Party;

    public void InitializeHeroManager()
    {
        EventBus.Subscribe(GameEvent.HeroRecruited, AddHeroToParty);
    }

    public void AddHeroToParty(object parameter)
    {
        Hero _hero = parameter as Hero;
    }

    public void RemoveHeroFromParty(Hero _hero)
    {

    }


}
