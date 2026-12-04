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

    private List<Hero> party { get; set; }
    public IReadOnlyList<Hero> m_Party { get; private set; }
    public int MaxPartySize { get; private set; }
    internal DialogueCoordinatorService DialogueCoordinator { get; set; }
    internal bool IsDialogueActive => DialogueCoordinator != null && DialogueCoordinator.BlocksGameplay;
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
        party = new List<Hero>();
        m_Party = party.AsReadOnly();

        enemyDefeatedSubscription?.Dispose();
        characterSizeSubscription?.Dispose();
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
        if (Leveling != LevelingMethod.Automatic || m_GameManager?.Economy == null || party == null)
            return;

        Hero next = null;
        foreach (Hero hero in party)
            if (hero.CanLevelUp && !hero.IsAscending &&
                (next == null || hero.currentLevel.Value < next.currentLevel.Value))
                next = hero;

        EconomyManager economy = m_GameManager.Economy;
        if (next != null && economy.Essence.Value - next.requiredEssence >= RecruitmentReserve())
            economy.TryLevelUp(next);
    }

    private int RecruitmentReserve()
    {
        if (party.Count >= MaxPartySize)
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
        if (party == null || party.Count >= MaxPartySize ||
            m_GameManager == null || m_GameSettings == null || m_GameSettings.gameSettings == null ||
            !GameManager.HasSpawnSlots(m_heroSlots, m_HeroContainer, party.Count + 1))
        {
            Debug.LogWarning("Cannot recruit hero: party is full or spawn settings or slots are unavailable.");
            return;
        }

        int cost = GetRecruitmentCost(prefab);
        EconomyManager economy = m_GameManager.Economy;
        if (cost > 0 && (economy == null || economy.Essence.Value < cost))
            return;

        if (!m_GameManager.TryCreateActor(prefab, m_HeroContainer, m_heroSlots[party.Count].position,
                m_GameSettings.gameSettings.CharacterSize, out Hero hero, initialLevel))
            return;

        if (cost > 0 && !economy.TryCommitEssenceCharge(cost))
        {
            GameManager.DiscardActor(hero);
            return;
        }

        party.Add(hero);
        if (m_GameManager.CurrentGameState == GameState.Resting)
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
        if (party.Count == 0 || prefab == null || !prefab.TryGetComponent(out Hero hero))
            return 0;

        HeroData data = hero.GetHeroData();
        return data == null ? 0 : Mathf.Max(0, data.recruitmentEssenceCost);
    }

    public void ResizeHeroes(float _)
    {
        foreach (Hero hero in party)
        {
            hero.transform.localScale = Vector3.one * m_GameSettings.gameSettings.CharacterSize;
        }
    }

    internal void HeroDied(Hero hero)
    {
        if (!PartyRetirement.Retire(party, hero)) return;
        if (party.Count == 0)
        {
            m_GameManager.GameOver(Unit.Value);
            RuntimeEvents.HeroPartyWiped.PublishSafely(Unit.Value, Debug.LogException);
        }
    }

    public void DismissHeroFromParty(Hero hero)
    {
        if (hero == null || !PartyRetirement.Retire(party, hero)) return;
        EncounterLog.Add(EncounterEvent.Roster, "left the party.", hero);
        GameManager.DiscardActor(hero);
    }

    public IReadOnlyList<Hero> GetHeroParty()
    {
        return m_Party;
    }

    internal int IndexOf(Hero hero) => party.IndexOf(hero);

    public Actor GetHeroAtPosition(int index)
    {
        if (index < 0 || index >= party.Count)
            return null;

        if (party[index] != null)
            return party[index];

        return null;
    }

    private void OrderHeroes()
    {
        // order party by preferred position
        for (int i = 0; i < party.Count; i++)
        {
            for (int j = 0; j < party.Count - 1; j++)
            {
                if (party[j].GetPreferredPosition() > party[j + 1].GetPreferredPosition())
                {
                    Hero temp = party[j];
                    party[j] = party[j + 1];
                    party[j + 1] = temp;
                }
            }
        }

        // Assign every slot before the movement coroutine reads them.
        for (int i = 0; i < party.Count; i++)
            party[i].currentPosition = i;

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
            foreach (Hero hero in party)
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
        if (damageInfo?.Attacker is Hero hero && hero != null && hero.IsAlive && party.Contains(hero) &&
            !m_GameManager.PlayHeroQuip(DialogueTrigger.EnemyKill, hero) && Random.value < Constants.QUIP_CHANCE)
            hero.SetQuipText(hero.GetHeroData().killQuip);
    }

    public bool IsHeroInParty(HeroClass heroClass)
    {
        foreach (Hero hero in party)
        {
            if (hero.GetHeroData().HeroClass == heroClass)
                return true;
        }
        return false;
    }

    public Hero GetHeroByClass(HeroClass heroClass)
    {
        foreach (Hero hero in party)
        {
            if (hero.GetHeroData().HeroClass == heroClass)
                return hero;
        }
        return null;
    }

}
}
