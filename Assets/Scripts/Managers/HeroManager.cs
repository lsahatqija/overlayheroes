using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Sisus.Init;
using IDisposable = System.IDisposable;
using OverlayHeroes.Platform;
using OverlayHeroes.Core;

namespace OverlayHeroes.Runtime
{

[Service]
public class HeroManager : MonoBehaviour<GameSettings, HeroSpawnPositionService>
{
    GameSettings m_GameSettings;
    HeroSpawnPositionService m_SpawnPositionService;
    GameManager m_GameManager;

    public List<Hero> m_Party { get; private set; }
    public int MaxPartySize { get; private set; }
    Transform m_HeroContainer;
    [SerializeField] List<Transform> m_heroSlots;

    private bool m_AbilityTokenAvailable;

    [SerializeField] TextMeshProUGUI m_xpText;
    IDisposable enemyDefeatedSubscription;
    IDisposable characterSizeSubscription;

    protected override void Init(GameSettings gameSettings, HeroSpawnPositionService spawnPositionService)
    {
        this.m_GameSettings = gameSettings;
        this.m_SpawnPositionService = spawnPositionService;
    }

    public void InitializeHeroManager(int partySize, GameManager gameManager)
    {
        m_GameManager = gameManager;
        MaxPartySize = partySize;
        m_Party = new List<Hero>();


        enemyDefeatedSubscription = CombatEvents.EnemyDefeated.Subscribe(SetKillQuip);
        characterSizeSubscription = RuntimeEvents.CharacterSizeChanged.Subscribe(ResizeHeroes);

        StartCoroutine(ResetAbilityToken());

        m_heroSlots = m_SpawnPositionService?.spawnSlots;
        m_HeroContainer = m_heroSlots != null && m_heroSlots.Count > 0 && m_heroSlots[0] != null
            ? m_heroSlots[0].parent : null;
    }

    private void OnDestroy()
    {
        enemyDefeatedSubscription?.Dispose();
        characterSizeSubscription?.Dispose();
    }

    internal RecruitList RecruitCatalog { get; set; }
    internal LevelingMethod Leveling => m_GameSettings?.gameSettings?.Leveling ?? LevelingMethod.Manual;

    private void Update()
    {
        if (Leveling != LevelingMethod.Automatic || m_GameManager?.Economy == null || m_Party == null)
            return;

        Hero next = null;
        foreach (Hero hero in m_Party)
            if (hero.CanLevelUp && (next == null || hero.currentLevel.Value < next.currentLevel.Value))
                next = hero;

        EconomyManager economy = m_GameManager.Economy;
        if (next != null && economy.Essence.Value - next.requiredEssence >= RecruitmentReserve())
            economy.TryLevelUp(next);
    }

    private int RecruitmentReserve()
    {
        if (m_Party.Count >= MaxPartySize)
            return 0;

        var recruits = (RecruitCatalog ?? RuntimeAssets.Catalog?.recruits)?.HeroPrefabs;
        int? cheapest = null;
        if (recruits != null)
            foreach (GameObject prefab in recruits)
                if (prefab != null && prefab.activeSelf && prefab.TryGetComponent(out Hero hero) &&
                    hero.enabled && hero.GetHeroData() != null)
                    cheapest = Mathf.Min(cheapest ?? int.MaxValue, GetRecruitmentCost(prefab));

        return cheapest ?? 0;
    }

    public void AddHeroToParty(object parameter) => RecruitHeroAtLevel(parameter as GameObject, 1);

    public void RecruitHeroAtLevel(GameObject prefab, int initialLevel)
    {
        if (m_Party == null || m_Party.Count >= MaxPartySize ||
            m_GameManager == null || m_GameSettings == null || m_GameSettings.gameSettings == null ||
            !GameManager.HasSpawnSlots(m_heroSlots, m_HeroContainer, m_Party.Count + 1))
        {
            Debug.LogWarning("Cannot recruit hero: party is full or spawn settings or slots are unavailable.");
            return;
        }

        int cost = GetRecruitmentCost(prefab);
        EconomyManager economy = m_GameManager.Economy;
        if (cost > 0 && (economy == null || economy.Essence.Value < cost))
            return;

        if (!m_GameManager.TryCreateActor(prefab, m_HeroContainer, m_heroSlots[m_Party.Count].position,
                m_GameSettings.gameSettings.CharacterSize, out Hero hero, initialLevel))
            return;

        if (cost > 0 && !economy.TryCommitEssenceCharge(cost))
        {
            GameManager.DiscardActor(hero);
            return;
        }

        m_Party.Add(hero);
        OrderHeroes();

        if (cost > 0)
            economy.Essence.NotifyCommittedValue();
        RuntimeEvents.HeroRecruited.Publish(hero);
    }

    private int GetRecruitmentCost(GameObject prefab)
    {
        if (m_Party.Count == 0 || prefab == null || !prefab.TryGetComponent(out Hero hero))
            return 0;

        HeroData data = hero.GetHeroData();
        return data == null ? 0 : Mathf.Max(0, data.recruitmentEssenceCost);
    }

    public void ResizeHeroes(float _)
    {
        foreach (Hero hero in m_Party)
        {
            hero.transform.localScale = Vector3.one * m_GameSettings.gameSettings.CharacterSize;
        }
    }

    public void HeroDied(object parameter)
    {
        Hero hero = parameter as Hero;
        RetireHero(hero);
        hero.Deinitialize(hero);
    }

    public void RemoveHeroFromParty(object parameter)
    {
        DamageInfo damageInfo = parameter as DamageInfo;
        Hero _hero = damageInfo.Target as Hero;
        
        RetireHero(_hero);
    }

    void RetireHero(Hero hero)
    {
        if (!PartyRetirement.Retire(m_Party, hero)) return;
        hero.gameObject.AddComponent<PresentationExpiry>().Schedule(5f);
        if (m_Party.Count == 0) RuntimeEvents.HeroPartyWiped.Publish(Unit.Value);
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

    public void SetKillQuip(DamageInfo damageInfo)
    {
        if (Random.Range(0f, 1f) > Constants.QUIP_CHANCE)
            return;

        if (damageInfo == null)
            return;
        damageInfo.Attacker.TryGetComponent(out Hero hero);
        if (hero != null && m_Party.Contains(hero))
        {
            hero.SetQuipText(hero.GetHeroData().killQuip);
        }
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
}
