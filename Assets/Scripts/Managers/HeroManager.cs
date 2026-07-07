using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Sisus.Init;

[Service]
public class HeroManager : MonoBehaviour<GameSettings, HeroSpawnPositionService>
{
    GameSettings m_GameSettings;
    HeroSpawnPositionService m_SpawnPositionService;

    public List<Hero> m_Party { get; private set; }
    public int MaxPartySize { get; private set; }
    Transform m_HeroContainer;
    [SerializeField] List<Transform> m_heroSlots;

    private bool m_AbilityTokenAvailable;

    int experiencePoints = 0;

    [SerializeField] TextMeshProUGUI m_xpText;

    protected override void Init(GameSettings gameSettings, HeroSpawnPositionService spawnPositionService)
    {
        this.m_GameSettings = gameSettings;
        this.m_SpawnPositionService = spawnPositionService;
    }

    public void InitializeHeroManager(int partySize)
    {
        MaxPartySize = partySize;
        m_Party = new List<Hero>();


        EventBus.Subscribe(GameEvent.HeroDamaged, HeroDamageReceived);
        EventBus.Subscribe(GameEvent.EnemyDefeated, GainXP);
        EventBus.Subscribe(GameEvent.EnemyDefeated, SetKillQuip);
        EventBus.Subscribe(GameEvent.CharacterSizeChanged, ResizeHeroes);

        StartCoroutine(ResetAbilityToken());

        SetXpText();

        m_heroSlots = m_SpawnPositionService.spawnSlots;
        m_HeroContainer = m_heroSlots[0].parent;
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe(GameEvent.HeroDamaged, HeroDamageReceived);
        EventBus.Unsubscribe(GameEvent.EnemyDefeated, GainXP);
        EventBus.Unsubscribe(GameEvent.EnemyDefeated, SetKillQuip);
    }

    public void AddHeroToParty(object parameter)
    {
        if (m_Party.Count >= MaxPartySize)
        {
            Logging.Instance.Log($"Cannot add more heroes to the party. Maximum limit of {MaxPartySize} reached.", LoggingLevel.Warning);
            return;
        }
        if (m_Party == null)
            m_Party = new List<Hero>();

        GameObject _heroGameObject = Instantiate(parameter as GameObject, m_HeroContainer);
        _heroGameObject.transform.position = m_heroSlots[m_Party.Count].position;
        _heroGameObject.transform.localScale = Vector3.one * m_GameSettings.gameSettings.CharacterSize;
        _heroGameObject.TryGetComponent(out Hero _hero);

        if (_hero == null)
            return;

        m_Party.Add(_hero);
        OrderHeroes();

        EventBus.Publish(GameEvent.HeroRecruited, _hero);
    }

    public void ResizeHeroes(object parameter)
    {
        foreach (Hero hero in m_Party)
        {
            hero.transform.localScale = Vector3.one * m_GameSettings.gameSettings.CharacterSize;
        }
    }

    public void HeroDied(object parameter)
    {
        Hero hero = parameter as Hero;

        StartCoroutine(RemoveHeroFromParty(hero));
        EventBus.Publish(GameEvent.HeroDied, hero);        
    }

    public void RemoveHeroFromParty(object parameter)
    {
        DamageInfo damageInfo = parameter as DamageInfo;
        Hero _hero = damageInfo.Target as Hero;
        
        StartCoroutine(RemoveHeroFromParty(_hero));
    }

    public IEnumerator RemoveHeroFromParty(Hero _hero)
    {
        if (m_Party.Contains(_hero))
        {
            if (m_Party.Count == 1)
            {
                EventBus.Publish(GameEvent.HeroPartyWiped, null);
            }

            yield return new WaitForSeconds(5f);

            m_Party.Remove(_hero);
            Destroy(_hero.gameObject);
        }

        /*if (m_Party.Count == 0)
        {
            EventBus.Publish(GameEvent.HeroPartyWiped, null);
        }*/
    }

    public void DismissHeroFromParty(Hero hero)
    {
        if (m_Party.Contains(hero))
        {
            m_Party.Remove(hero);
            Destroy(hero.gameObject);
        }
    }

    public List<Hero> GetHeroParty()
    {
        return m_Party;
    }

    public Actor GetHeroAtPosition(int index)
    {
        if (index < 0 || index >= m_Party.Count)
            return null;

        if (m_Party[index] != null)
            return m_Party[index];

        return null;
    }

    private void OrderHeroes()
    {
        // order party by preferred position
        for (int i = 0; i < m_Party.Count; i++)
        {
            for (int j = 0; j < m_Party.Count - 1; j++)
            {
                if (m_Party[j].GetPreferredPosition() > m_Party[j + 1].GetPreferredPosition())
                {
                    Hero temp = m_Party[j];
                    m_Party[j] = m_Party[j + 1];
                    m_Party[j + 1] = temp;
                }
            }
        }

        // set hero positions
        for (int i = 0; i < m_Party.Count; i++)
        {
            //m_Party[i].transform.position = m_heroSlots[i].position;
            StartCoroutine(MoveHeroToPosition(m_Party[i], m_heroSlots[i].position));
            m_Party[i].currentPosition = i;
        }
    }

    IEnumerator MoveHeroToPosition(Hero H, Vector3 pos)
    {
        while (Vector3.Distance(H.transform.position, pos) > .1f)
        {
            H.transform.position = Vector3.Lerp(H.transform.position, pos, Time.deltaTime * 5f);
            yield return null;
        }
        H.transform.position = pos;

        foreach (Hero hero in m_Party)
        {
            hero.ToggleLevelUpButton(experiencePoints);
        }
    }

    public void HeroDamageReceived(object parameter)
    {
        DamageInfo damageInfo = parameter as DamageInfo;

        Hero _hero = damageInfo.Target as Hero;
        if (m_Party.Contains(_hero))
        {
            _hero.TakeDamage(damageInfo);
        }
    }

    public bool RequestAbilityUse()
    {
        if (!m_AbilityTokenAvailable)
            return false;
        StartCoroutine(ResetAbilityToken());
        return true;
    }

    IEnumerator ResetAbilityToken()
    {
        m_AbilityTokenAvailable = false;
        yield return new WaitForSeconds(Constants.ABILITY_TOKEN_RESET_TIME);
        m_AbilityTokenAvailable = true;
    }

    public void GainXP(object parameter)
    {
        DamageInfo damageInfo = parameter as DamageInfo;

        if (damageInfo == null || damageInfo.Attacker == null || !(damageInfo.Attacker is Hero))
            return;
        experiencePoints += damageInfo.Target.xpValue;
        SetXpText();
        foreach (Hero hero in m_Party)
        {
            hero.ToggleLevelUpButton(experiencePoints);
        }        
    }

    public void SetKillQuip(object parameter)
    {
        if (Random.Range(0f, 1f) > Constants.QUIP_CHANCE)
            return;

        DamageInfo damageInfo = parameter as DamageInfo;
        damageInfo.Attacker.TryGetComponent(out Hero hero);
        if (hero != null && m_Party.Contains(hero))
        {
            hero.SetQuipText(hero.GetHeroData().killQuip);
        }
    }

    public void ReduceXP(int amount)
    {
        experiencePoints -= amount;

        foreach (Hero hero in m_Party)
        {
            hero.ToggleLevelUpButton(experiencePoints);
        }
    }

    public void LevelUpHero(Hero hero)
    {
        if (!m_Party.Contains(hero))
            return;
        
        int reqXp = hero.requiredXP;
        if (reqXp > experiencePoints)
        {
            Debug.LogWarning($"Not enough XP to level up {hero.name}. Required: {reqXp}, Available: {experiencePoints}");
            return;
        }
        hero.LevelUp();
        ReduceXP(reqXp);
        //EventBus.Publish(GameEvent.HeroLeveledUp, hero);
        SetXpText();
    }

    public void SetXpText()
    {
        if (m_xpText == null)
        {
            Logging.Instance.Log("XP Text is not assigned in HeroManager.", LoggingLevel.Warning);
            return;
        }
        m_xpText.SetText($"XP " + experiencePoints);
    }

    public int GetXpAvailable()
    {
        return experiencePoints;
    }

    public bool IsHeroInParty(HeroClass heroClass)
    {
        foreach (Hero hero in m_Party)
        {
            if (hero.GetHeroData().HeroClass == heroClass)
                return true;
        }
        return false;
    }

    public Hero GetHeroByClass(HeroClass heroClass)
    {
        foreach (Hero hero in m_Party)
        {
            if (hero.GetHeroData().HeroClass == heroClass)
                return hero;
        }
        return null;
    }

}
