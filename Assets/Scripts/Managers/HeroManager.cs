using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Sisus.Init;
using IDisposable = System.IDisposable;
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
    internal DialogueCoordinatorService DialogueCoordinator { get; set; }
    internal bool IsDialogueActive => DialogueCoordinator != null && DialogueCoordinator.Queue?.IsActive == true;
    Transform m_HeroContainer;
    [SerializeField] List<Transform> m_heroSlots;
    IEnumerator partyMovement;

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

    private void OnDisable()
    {
        if (partyMovement != null)
            StopCoroutine(partyMovement);
        partyMovement = null;
    }

    internal RecruitList RecruitCatalog { get; set; }
    internal LevelingMethod Leveling => m_GameSettings?.gameSettings?.Leveling ?? LevelingMethod.Manual;

    private void Update()
    {
        if (Leveling != LevelingMethod.Automatic || m_GameManager?.Economy == null || m_Party == null)
            return;

        Hero next = null;
        foreach (Hero hero in m_Party)
            if (hero.CanLevelUp && !hero.IsAscending &&
                (next == null || hero.currentLevel.Value < next.currentLevel.Value))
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
        if (m_GameManager.IsEncounterResting)
            hero.SetEncounterResting(true);
        OrderHeroes();

        if (cost > 0)
            economy.Essence.NotifyCommittedValue();
        if (!EncounterLog.Active)
            EncounterLog.Begin();
        EncounterLog.Add(EncounterEvent.Recruitment, cost.ToString(), hero);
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

    internal void HeroDied(Hero hero)
    {
        if (!PartyRetirement.Retire(m_Party, hero)) return;
        if (m_Party.Count == 0)
            RuntimeEvents.HeroPartyWiped.PublishSafely(Unit.Value, Debug.LogException);
    }

    public void DismissHeroFromParty(Hero hero)
    {
        if (hero == null || !PartyRetirement.Retire(m_Party, hero)) return;
        EncounterLog.Add(EncounterEvent.Roster, "left the party.", hero);
        GameManager.DiscardActor(hero);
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

        // Assign every slot before the movement coroutine reads them.
        for (int i = 0; i < m_Party.Count; i++)
            m_Party[i].currentPosition = i;

        if (partyMovement == null)
        {
            partyMovement = MovePartyIntoPosition();
            StartCoroutine(partyMovement);
        }
    }

    IEnumerator MovePartyIntoPosition()
    {
        while (true)
        {
            bool moving = false;
            foreach (Hero hero in m_Party)
            {
                if (hero == null || !hero.IsAlive)
                    continue;

                Transform heroTransform = hero.transform;
                Vector3 position = heroTransform.position;
                Vector3 destination = m_heroSlots[hero.currentPosition].position;
                if (Vector3.Distance(position, destination) <= .1f)
                {
                    heroTransform.position = destination;
                    continue;
                }

                heroTransform.position = Vector3.Lerp(position, destination, Time.deltaTime * 5f);
                moving = true;
            }

            if (!moving)
                break;
            yield return null;
        }

        partyMovement = null;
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
        if (damageInfo.Attacker is Hero hero && hero != null && m_Party.Contains(hero))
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
