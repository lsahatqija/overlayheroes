using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Sisus.Init;
using IDisposable = System.IDisposable;
using OverlayHeroes.Core;

namespace OverlayHeroes.Runtime
{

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
    private HealingPotionCooldown healingPotionCooldown;

    [SerializeField] TextMeshProUGUI m_xpText;
    [SerializeField, Min(0f)] float quipActorGapSeconds = 2f;
    QuipPlayback quipPlayback;
    IDisposable damageQuipSubscription;
    IDisposable healingQuipSubscription;
    IDisposable waveQuipSubscription;
    IDisposable bossQuipSubscription;
    IDisposable enemyDefeatedSubscription;
    IDisposable characterSizeSubscription;
    IDisposable characterSpacingSubscription;

    protected override void Init(GameSettings gameSettings, HeroSpawnPositionService spawnPositionService)
    {
        this.m_GameSettings = gameSettings;
        this.m_SpawnPositionService = spawnPositionService;
    }

    public void InitializeHeroManager(int partySize, GameManager gameManager)
    {
        m_GameManager = gameManager;
        MaxPartySize = partySize;
        healingPotionCooldown = default;
        party = new List<Hero>();
        m_Party = party.AsReadOnly();

        DisposeQuipSubscriptions();
        quipPlayback = new QuipPlayback();
        damageQuipSubscription = CombatEvents.DamageResolved.Subscribe(PlayDamageQuips);
        healingQuipSubscription = CombatEvents.HealingResolved.Subscribe(PlayHealingQuips);
        waveQuipSubscription = RuntimeEvents.WaveCompleted.Subscribe(_ => quipPlayback.CompleteWave());
        bossQuipSubscription = RuntimeEvents.BossDefeated.Subscribe(_ => quipPlayback.CompleteWave());
        enemyDefeatedSubscription?.Dispose();
        characterSizeSubscription?.Dispose();
        characterSpacingSubscription?.Dispose();
        enemyDefeatedSubscription = CombatEvents.EnemyDefeated.Subscribe(SetKillQuip);
        characterSizeSubscription = RuntimeEvents.CharacterSizeChanged.Subscribe(ResizeHeroes);
        characterSpacingSubscription = RuntimeEvents.CharacterSpacingChanged.Subscribe(_ => MovePartyToSlots());

        StartCoroutine(ResetAbilityToken());

        m_heroSlots = m_SpawnPositionService?.spawnSlots;
        m_HeroContainer = m_heroSlots != null && m_heroSlots.Count > 0 && m_heroSlots[0] != null
            ? m_heroSlots[0].parent : null;
    }

    private void OnDestroy()
    {
        DisposeQuipSubscriptions();
        enemyDefeatedSubscription?.Dispose();
        characterSizeSubscription?.Dispose();
        characterSpacingSubscription?.Dispose();
    }

    private void OnDisable()
    {
        if (partyMovement != null)
            StopCoroutine(partyMovement);
        partyMovement = null;
    }

    internal RecruitList RecruitCatalog { get; set; }
    internal event System.Action RosterChanged;

    internal bool HasRecruited(HeroClass heroClass) =>
        party?.Exists(member => member != null && member.GetHeroData()?.HeroClass == heroClass) == true;
    internal LevelingMethod Leveling => m_GameSettings?.gameSettings?.Leveling ?? LevelingMethod.Manual;

    private void Update() => m_GameManager?.AutoLevelHeroes();

    public void AddHeroToParty(object parameter) => RecruitHeroAtLevel(parameter as GameObject, 1);

    public void RecruitHeroAtLevel(GameObject prefab, int initialLevel)
    {
        if (party == null || m_GameManager == null || m_GameSettings?.gameSettings == null)
        {
            Debug.LogWarning("Cannot recruit hero: party is full or spawn settings or slots are unavailable.");
            return;
        }

        int? price = m_GameManager.GetRecruitmentCost(prefab, out IGameMode recruitingMode);
        if (!price.HasValue)
            return;
        bool startsNewParty = recruitingMode.StartsNewPartyOnRecruit;
        int slot = startsNewParty ? 0 : party.Count;
        if (slot >= MaxPartySize || !GameManager.HasSpawnSlots(m_heroSlots, m_HeroContainer, slot + 1))
        {
            Debug.LogWarning("Cannot recruit hero: party is full or spawn settings or slots are unavailable.");
            return;
        }

        int cost = price.Value;
        EconomyManager economy = m_GameManager.Economy;
        if (cost > 0 && (economy == null || economy.Essence.Value < cost))
            return;

        if (!m_GameManager.TryCreateActor(prefab, m_HeroContainer, m_heroSlots[slot].position,
                m_GameSettings.gameSettings.CharacterSize, out Hero hero, initialLevel))
            return;

        if (!ReferenceEquals(recruitingMode, m_GameManager.ActiveMode) ||
            startsNewParty != recruitingMode.StartsNewPartyOnRecruit ||
            (!startsNewParty && slot != party.Count) ||
            m_GameManager.GetRecruitmentCost(prefab, out _) != price ||
            (cost > 0 && !economy.TryCommitEssenceCharge(cost)))
        {
            GameManager.DiscardActor(hero);
            return;
        }

        if (startsNewParty)
            ReplaceParty(new[] { hero });
        else
            party.Add(hero);
        if (m_GameManager.CurrentGameState == GameState.Resting)
            hero.SetEncounterResting(true);
        OrderHeroes();

        if (cost > 0)
            economy.NotifyEssenceTransaction(-cost);
        if (!EncounterLog.Active)
            EncounterLog.Begin();
        EncounterLog.Add(EncounterEvent.Recruitment, cost.ToString(), hero);
        m_GameManager.RecruitmentCommitted(recruitingMode, hero);
        RosterChanged?.Invoke();
        RuntimeEvents.HeroRecruited.Publish(hero);
        TryPlayQuip(hero, QuipTrigger.OnRecruit);
    }

    internal void CancelPendingCasts()
    {
        if (party == null)
            return;
        foreach (Hero hero in party.ToArray())
            if (hero != null)
            {
                try { hero.CancelPendingCast(); }
                catch (System.Exception exception) { Debug.LogException(exception, hero); }
            }
    }

    internal bool TryRestoreParty(HeroSave[] saved, System.Func<bool> canCommit)
    {
        var catalog = (RecruitCatalog ?? RuntimeAssets.Catalog?.recruits)?.HeroPrefabs;
        if (party == null || catalog == null || saved.Length > MaxPartySize ||
            m_GameSettings?.gameSettings == null || !GameManager.HasSpawnSlots(m_heroSlots, m_HeroContainer, saved.Length))
            return false;

        var staged = new List<Hero>(saved.Length);
        var restoredClasses = new HashSet<HeroClass>();
        try
        {
            foreach (HeroSave member in saved)
            {
                if (member?.attributes == null || member.level < 1 || !canCommit())
                    return false;

                // Older saves could contain multiple recruits of the same authored hero.
                if (!restoredClasses.Add(member.heroClass))
                    continue;

                GameObject prefab = catalog.Find(candidate => candidate != null && candidate.TryGetComponent(out Hero hero) &&
                    hero.GetHeroData()?.HeroClass == member.heroClass);
                if (prefab == null)
                    continue;
                if (!m_GameManager.TryCreateActor(prefab, m_HeroContainer, m_heroSlots[staged.Count].position,
                        m_GameSettings.gameSettings.CharacterSize, out Hero restored, member.level))
                    return false;

                staged.Add(restored);
                restored.RestoreAttributes(member.attributes);
            }

            if (staged.Count == 0 || !canCommit())
                return false;

            ReplaceParty(staged);
            staged.Clear();
            OrderHeroes();
            RosterChanged?.Invoke();
            return true;
        }
        catch (System.InvalidOperationException exception)
        {
            Debug.LogWarning($"Campaign party could not be restored. {exception.Message}");
            return false;
        }
        finally
        {
            foreach (Hero hero in staged)
                GameManager.DiscardActor(hero);
        }
    }

    internal void ClearParty()
    {
        ReplaceParty(System.Array.Empty<Hero>());
        RosterChanged?.Invoke();
    }

    void ReplaceParty(IEnumerable<Hero> replacement)
    {
        Hero[] previous = party.ToArray();
        party.Clear();
        party.AddRange(replacement);
        foreach (Hero hero in previous)
            if (hero != null)
                GameManager.DiscardActor(hero);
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
        m_GameManager.Campaign?.RecordTarotHeroDeath();
        RosterChanged?.Invoke();
        if (party.Count > 0)
            m_GameManager.Campaign?.HeroDepartureCommitted();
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
        m_GameManager.Inventory?.RosterChanged();
        m_GameManager.Campaign?.HeroDepartureCommitted();
        RosterChanged?.Invoke();
    }

    public IReadOnlyList<Hero> GetHeroParty()
    {
        return m_Party;
    }

    internal int IndexOf(Hero hero) => party.IndexOf(hero);

    internal float HealingPotionCooldownRemaining => healingPotionCooldown.RemainingAt(Time.timeAsDouble);
    internal float HealingPotionCooldownDuration => healingPotionCooldown.Duration;
    internal int HealingPotionCooldownBoost =>
        Mathf.RoundToInt(healingPotionCooldown.TierDurationAt(Time.timeAsDouble) / Constants.HEALING_POTION_BASE_COOLDOWN_SECONDS) - 1;

    internal bool CanReceiveHealingPotion(Hero hero) =>
        hero != null && hero.CanReceiveAbilityEffects && hero.HealthPercentage() < 1f;

    internal bool TryUseHealingPotion(Hero hero)
    {
        double now = Time.timeAsDouble;
        if (healingPotionCooldown.RemainingAt(now) > 0f || !CanReceiveHealingPotion(hero) || party?.Contains(hero) != true)
            return false;

        HealingPotionCooldown previousCooldown = healingPotionCooldown;
        healingPotionCooldown = healingPotionCooldown.AfterUse(now);
        float amount = hero.GetCombatantState().MaximumHealth * Constants.HEALING_POTION_HEALTH_FRACTION;
        if (hero.RestoreCastResources(amount, 0f) > 0f)
            return true;

        healingPotionCooldown = previousCooldown;
        return false;
    }

    internal readonly struct HealingPotionCooldown
    {
        readonly double usedAt;
        internal float Duration { get; }

        private HealingPotionCooldown(double usedAt, float duration)
        {
            this.usedAt = usedAt;
            Duration = duration;
        }

        internal float RemainingAt(double now) => Mathf.Max(0f, (float)(usedAt + Duration - now));

        internal float TierDurationAt(double now)
        {
            const float step = Constants.HEALING_POTION_BASE_COOLDOWN_SECONDS;
            double elapsedWindows = System.Math.Floor((now - usedAt) / Constants.HEALING_POTION_TIER_WINDOW_SECONDS);
            return (float)System.Math.Max(step, Duration - elapsedWindows * step);
        }

        internal HealingPotionCooldown AfterUse(double now)
        {
            const float step = Constants.HEALING_POTION_BASE_COOLDOWN_SECONDS;
            if (Duration == 0f)
                return new HealingPotionCooldown(now, step);

            float duration = now - usedAt < Constants.HEALING_POTION_TIER_WINDOW_SECONDS
                ? Mathf.Min(Constants.HEALING_POTION_MAX_COOLDOWN_SECONDS, Duration + step)
                : TierDurationAt(now);
            return new HealingPotionCooldown(now, duration);
        }
    }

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

        MovePartyToSlots();
    }

    void MovePartyToSlots()
    {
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
            !m_GameManager.PlayHeroQuip(DialogueTrigger.EnemyKill, hero))
            TryPlayQuip(hero, QuipTrigger.OnKill);
    }

    void DisposeQuipSubscriptions()
    {
        damageQuipSubscription?.Dispose();
        healingQuipSubscription?.Dispose();
        waveQuipSubscription?.Dispose();
        bossQuipSubscription?.Dispose();
    }

    internal bool TryPlayQuip(Actor actor, QuipTrigger trigger)
    {
        if (actor is not Hero hero || hero == null || IsDialogueActive ||
            GameSettings.CurrentDialogueMode == DialogueMode.Off ||
            (trigger != QuipTrigger.OnDeath && (!hero.IsAlive || party?.Contains(hero) != true)))
            return false;

        return quipPlayback?.TryPlay(hero, trigger, quipActorGapSeconds) == true;
    }

    void PlayDamageQuips(DamageObject damage)
    {
        if (damage.DamageAmount <= 0f)
            return;
        TryPlayQuip(damage.Attacker, QuipTrigger.OnDamageDealt);
        TryPlayQuip(damage.Target, QuipTrigger.OnDamageTaken);
    }

    void PlayHealingQuips(HealInfo healing)
    {
        TryPlayQuip(healing.Healer, QuipTrigger.OnHealingDealt);
        TryPlayQuip(healing.Target, QuipTrigger.OnHealed);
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
