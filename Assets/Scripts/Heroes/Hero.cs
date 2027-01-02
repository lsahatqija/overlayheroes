using System.Linq;
using UnityEngine;
using System.Collections;
using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Sisus.Init;
using OverlayHeroes.Combat;

namespace OverlayHeroes.Runtime
{

public class Hero : Actor
{
    [SerializeField] HeroData m_heroData;

    public System.Numerics.BigInteger requiredEssence { get; private set; }
    internal bool LevelingInProgress { get; set; }

    public int currentPosition;

    HeroEquipment equipment;
    Coroutine quipCoroutine;
    double lastQuipEnd = double.NegativeInfinity;
    internal string CurrentQuip { get; private set; } = string.Empty;

    protected override void InitializeActorData(int initialLevel)
    {
        var result = LevelingService.CalculateHero(m_heroData, initialLevel);

        m_BaseAttributes = m_heroData.heroAttributes;
        m_BaseActorStats = m_heroData.baseStats;

        PreventOneShot = true;
        requiredEssence = result.NextCost;
        m_CurrentAttributes = result.Attributes;
        ApplyBaseStats(result.Stats);
        currentLevel.Value = initialLevel;
        InitializeAbilities(m_heroData.abilities);
        CombatantState.Modifiers.Changed += RefreshAttributeModifiers;
        if (m_GameManager?.Inventory is CampaignInventory inventory)
            AttachEquipment(inventory);
        m_GameManager?.TarotLoadout.AddHero(CombatantState, RestoreTarotHealth);
    }

    #region Leveling
    internal void RestoreAttributes(Attributes saved)
    {
        long points = 0;
        foreach (AttributeList kind in Attributes.Kinds)
        {
            long gained = (long)saved[kind] - m_BaseAttributes[kind];
            if (gained < 0)
                throw new InvalidOperationException("Saved attributes are below the hero's starting attributes.");
            points += gained;
        }
        if (points != currentLevel.Value - 1)
            throw new InvalidOperationException("Saved attributes do not match the hero's level.");

        m_CurrentAttributes = saved.Copy();
        ApplyBaseStats(DeriveEffectiveStats(m_CurrentAttributes, currentLevel.Value));
    }

    [ContextMenu("Level Up")]
    public bool LevelUp()
    {
        return m_GameManager.TryLevelUp(this);
    }

    internal void ApplyLevelUp(int level, Attributes attributes, ActorStats stats, System.Numerics.BigInteger nextCost)
    {
        m_CurrentAttributes = attributes;
        requiredEssence = nextCost;
        ApplyLevelUpStats(stats);
        currentLevel.SetWithoutNotify(level);
        BeginAscending();
    }

    internal void NotifyLevelUp()
    {
        currentLevel.NotifyCommittedValue();
        NotifyLevelUpResources();
        try
        {
            EncounterLog.Add(EncounterEvent.Level, currentLevel.Value.ToString(), this);
            RuntimeEvents.HeroLeveledUp.Publish(this);
            if (IsAlive && isActiveAndEnabled && m_HeroManager.GetHeroParty()?.Contains(this) == true)
            {
                bool playedDialogue = m_GameManager.PlayHeroQuip(DialogueTrigger.SelfAscending, this);
                m_GameManager.PlayHeroQuip(DialogueTrigger.HeroAscending, this);
                if (!playedDialogue)
                    m_HeroManager.TryPlayQuip(this, QuipTrigger.OnAscend);
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
        }
    }

    public bool CanLevelUp => LevelingService.CanLevel(this);
    #endregion

    internal ActorStats DeriveEffectiveStats(Attributes progression, int level) =>
        ActorProgression.DeriveWithModifiers(m_BaseActorStats, m_BaseAttributes, progression, level,
            CombatantState.Modifiers);

    void RefreshAttributeModifiers(CombatStat stat)
    {
        if (stat >= CombatStat.Vitality && stat <= CombatStat.Luck)
        {
            CombatantState.UpdateBaseStats(CombatantStateFactory.ToCombatStats(
                DeriveEffectiveStats(m_CurrentAttributes, currentLevel.Value)));
            if (IsAlive)
                NotifyLevelUpResources();
        }
    }

    internal void AttachEquipment(CampaignInventory inventory)
    {
        equipment?.Dispose();
        equipment = new HeroEquipment(this, inventory, m_heroData.HeroClass);
    }

    internal IDisposable TryActivateEquipmentEffect(string itemId, string effectId, float durationSeconds) =>
        IsAlive ? equipment?.TryActivate(itemId, effectId, durationSeconds) : null;

    protected override void AdvanceActorEffects(float seconds) => equipment?.Advance(seconds);

    protected override void ReleaseActorEffects()
    {
        if (CombatantState == null)
            return;
        equipment?.Dispose();
        equipment = null;
        m_GameManager?.TarotLoadout.RemoveHero(CombatantState.Modifiers);
        CombatantState.Modifiers.Changed -= RefreshAttributeModifiers;
    }

    protected override void BeforeDeathTeardown() => equipment?.CancelPendingChanges();

    protected override void Die(DamageInfo damage)
    {
        m_HeroManager.HeroDied(this);

        bool playedDialogue = m_GameManager.PlayHeroQuip(DialogueTrigger.SelfDeath, this);
        m_GameManager.PlayHeroQuip(DialogueTrigger.HeroDeath, this);
        if (!playedDialogue)
            m_HeroManager.TryPlayQuip(this, QuipTrigger.OnDeath);
    }

    public override void Deinitialize(object parameter)
    {
    }

    public int GetPreferredPosition()
    {
        return m_heroData.positionPreference;
    }

    public HeroData GetHeroData()
    {
        return m_heroData;
    }

    internal bool CanPlayStandaloneQuip(float gap) =>
        isActiveAndEnabled && string.IsNullOrEmpty(CurrentQuip) &&
        Time.unscaledTimeAsDouble >= lastQuipEnd + gap;

    internal bool ShowQuip(string text)
    {
        if (!isActiveAndEnabled || string.IsNullOrWhiteSpace(text) || GameSettings.CurrentDialogueMode == DialogueMode.Off)
            return false;
        ClearQuip();
        quipCoroutine = StartCoroutine(QuipRoutine(text));
        return true;
    }

    internal void ClearQuip()
    {
        if (!string.IsNullOrEmpty(CurrentQuip))
            lastQuipEnd = Time.unscaledTimeAsDouble;
        if (quipCoroutine != null)
            StopCoroutine(quipCoroutine);
        quipCoroutine = null;
        CurrentQuip = string.Empty;
    }

    IEnumerator QuipRoutine(string txt)
    {
        CurrentQuip = txt;
        yield return new WaitForSecondsRealtime(Constants.QUIP_SECONDS);
        lastQuipEnd = Time.unscaledTimeAsDouble;
        CurrentQuip = string.Empty;
        quipCoroutine = null;
    }
}
}
