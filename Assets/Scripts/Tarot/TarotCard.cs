using UnityEngine;
using Sisus.Init;
using System.Collections.Generic;
using System;
using OverlayHeroes.Loadouts;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "New Tarot Card", menuName = "Tarot/Tarot Card")]
public class TarotCard : ScriptableObject<HeroManager, EnemyManager>
{
    protected HeroManager m_heroManager;
    protected EnemyManager m_enemyManager;

    public string cardId;
    public string cardNameKey;
    public string cardName;
    public string cardSubtitle;
    [TextArea] public string cardDescription;
    [TextArea] public string cardFlavorText;
    public Sprite cardSprite;
    public EffectActivation activation;
    [Min(0f)] public float cooldownSeconds;
    [Min(0)] public int charges;
    public List<CombatModifierDefinition> modifiers = new List<CombatModifierDefinition>();

    [Header("Ranked Progression")]
    public TarotMilestoneAuthoring unlockMilestone = new TarotMilestoneAuthoring();
    public List<TarotRankAuthoring> ranks = new List<TarotRankAuthoring>();

    public TarotDefinition CreateDefinition()
    {
        string localizationKey = string.IsNullOrWhiteSpace(cardNameKey) ? name : cardNameKey;
        if (ranks == null || ranks.Count == 0)
            return new TarotDefinition(LoadoutAuthoring.Create(
                string.IsNullOrWhiteSpace(cardId) ? name : cardId,
                localizationKey, activation, modifiers, cooldownSeconds, charges));

        if (string.IsNullOrWhiteSpace(cardId))
            throw new InvalidOperationException($"Ranked tarot card '{name}' requires an explicit card ID.");

        var definitions = new List<TarotRankDefinition>(ranks.Count);
        for (int index = 0; index < ranks.Count; index++)
        {
            TarotRankAuthoring rank = ranks[index];
            if (rank == null)
                throw new InvalidOperationException($"Tarot card '{cardId}' is missing rank {index + 1}.");
            definitions.Add(rank.Create(cardId, localizationKey, index > 0));
        }
        return new TarotDefinition(unlockMilestone?.Create(), definitions);
    }

    protected override void Init(HeroManager heroManager, EnemyManager enemyManager)
    {
        m_heroManager = heroManager;
        m_enemyManager = enemyManager;
    }
}

[Serializable]
public sealed class TarotMilestoneAuthoring
{
    public TarotMilestoneMetric metric;
    [Min(1)] public int count = 1;
    [Tooltip("Health fraction, seconds, or quantity required by the selected metric.")]
    public float conditionThreshold;
    public EnemyTags enemyTag;
    public DamageType damageType;

    public TarotMilestone Create() => new TarotMilestone(metric, count, conditionThreshold,
        metric == TarotMilestoneMetric.TaggedEnemyKills ? enemyTag : (EnemyTags?)null,
        metric == TarotMilestoneMetric.TypedHits ? damageType : (DamageType?)null);
}

[Serializable]
public sealed class TarotRankAuthoring
{
    public TarotMilestoneAuthoring milestone = new TarotMilestoneAuthoring();
    public TarotTarget target;
    public TarotEffectTrigger trigger;
    public TarotEffectKind kind;
    [Tooltip("Health fraction, seconds, or living hero count required by the selected trigger.")]
    public float triggerThreshold;
    [Tooltip("Multiplier factor per stack for damage effects, or the fraction of maximum health restored.")]
    public float magnitude;
    [Min(1)] public int maxStacks = 1;
    public bool filterDamageType;
    public DamageType damageType;
    public List<CombatModifierDefinition> modifiers = new List<CombatModifierDefinition>();

    internal TarotRankDefinition Create(string id, string localizationKey, bool requiresMilestone)
    {
        EffectActivation activation = trigger == TarotEffectTrigger.Always && kind == TarotEffectKind.StatModifiers
            ? EffectActivation.Passive : EffectActivation.Triggered;
        EffectDefinition effect = LoadoutAuthoring.Create(id, localizationKey, activation, modifiers, 0f, 0);
        return new TarotRankDefinition(effect, requiresMilestone ? milestone?.Create() : null,
            target, trigger, kind, triggerThreshold, magnitude, maxStacks,
            filterDamageType ? damageType : (DamageType?)null);
    }
}
}
