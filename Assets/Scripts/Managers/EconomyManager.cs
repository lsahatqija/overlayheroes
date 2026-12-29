using Sisus.Init;
using System;
using System.Numerics;
using System.Collections.Generic;
using UnityEngine;
using OverlayHeroes.Progression;
using OverlayHeroes.Core;

namespace OverlayHeroes.Runtime
{

[Service]
public class EconomyManager : MonoBehaviour<GameSettings>
{
    GameSettings m_GameSettings;

    public ActionStat<int> Gold { get; private set; } = new ActionStat<int>();
    public ActionStat<BigInteger> Essence { get; } = new ActionStat<BigInteger>();
    public BigInteger EssenceEarned { get; private set; }
    internal Signal<BigInteger> EssenceChanged { get; } = new Signal<BigInteger>();
    private readonly List<FoundItem> items = new List<FoundItem>();
    public IReadOnlyList<FoundItem> Items => items.AsReadOnly();
    public float EssenceScaling { get; private set; } = 1f;


    protected override void Init(GameSettings argument)
    {
        m_GameSettings = argument;
    }

    public void InitializeEconomyManager()
    {
        // Initialize economy-related data here

        // Load saved gold and Essence from persistent storage.
        Gold.Value = 0;
        EssenceEarned = 0;
        Essence.Value = 0;
        items.Clear();
    }

    public void SetEssenceScaling(float scaling)
    {
        EssenceScaling = scaling;
    }

    internal void RestoreEssence(BigInteger balance, BigInteger earned)
    {
        EssenceEarned = earned;
        Essence.SetWithoutNotify(balance);
        Essence.NotifyCommittedValue();
    }

    public void AddGold(int amount)
    {
        Gold.Add(amount);
    }

    internal void AwardEnemyDefeat(Enemy enemy, Hero hero)
    {
        int scale = Mathf.Max(0, Mathf.RoundToInt(EssenceScaling * 1000f));
        BigInteger reward = enemy.EssenceReward * scale / 1000;
        float discovery = hero.CombatantState.GetStat(OverlayHeroes.Combat.CombatStat.Discovery);
        if (UnityEngine.Random.value < discovery)
        {
            var catalog = RuntimeAssets.Catalog?.items?.EnemyLootCandidates;
            ItemBaseAsset item = catalog != null && catalog.Count > 0
                ? catalog[UnityEngine.Random.Range(0, catalog.Count)] : null;
            if (item != null && UnityEngine.Random.value < .5f)
            {
                items.Add(new FoundItem(item, enemy.currentLevel.Value));
                EncounterLog.Add(EncounterEvent.Reward, $"The party found {EncounterLogEntry.Bold(item.name)}.");
            }
            else
                reward += reward / 2;
        }
        if (reward.Sign > 0)
            EncounterLog.Add(EncounterEvent.Reward, $"The party earned {reward} Essence.", detail: enemy.GetEnemyData()?.EnemyType != EnemyRank.Boss);
        CreditEssence(reward);
    }

    public bool TrySellItem(FoundItem item)
    {
        if (!items.Remove(item))
            return false;
        CreditEssence(item.SaleValue);
        return true;
    }

    internal void CreditEssence(BigInteger amount)
    {
        if (amount.Sign <= 0)
            return;

        EssenceEarned += amount;
        Essence.SetWithoutNotify(Essence.Value + amount);
        NotifyEssenceTransaction(amount);
    }

    public bool TrySpendEssence(BigInteger amount)
    {
        if (!TryCommitEssenceCharge(amount))
            return false;
        NotifyEssenceTransaction(-amount);
        return true;
    }

    internal void NotifyEssenceTransaction(BigInteger change)
    {
        Essence.NotifyCommittedValue();
        if (!change.IsZero)
            EssenceChanged.PublishSafely(change, Debug.LogException);
    }

    public bool TryLevelUp(Hero hero) => TryLevelUp(hero, AttributeList.None);

    public bool TryLevelUp(Hero hero, AttributeList choice) => LevelingService.TryPurchaseLevel(hero, this, choice);

    internal bool TryCommitEssenceCharge(BigInteger cost)
    {
        if (cost.Sign < 0 || Essence.Value < cost)
            return false;

        Essence.SetWithoutNotify(Essence.Value - cost);
        return true;
    }

}

public sealed class FoundItem
{
    internal FoundItem(ItemBaseAsset definition, int level)
    {
        Definition = definition;
        Level = level;
        BigInteger baseValue = (BigInteger)Math.Max(0, definition.essenceSaleValue) * (level + 9L) / 10;
        SaleValue = ActorProgression.ScaleReward(baseValue, level);
    }

    public ItemBaseAsset Definition { get; }
    public int Level { get; }
    public BigInteger SaleValue { get; }
}

public class ActionStat<T>
{
    public event Action<T> OnValueChanged;
    private T _value;
    public T Value
    {
        get => _value;
        set
        {
            _value = value;
            OnValueChanged?.Invoke(_value);
        }
    }
    internal void SetWithoutNotify(T value) => _value = value;

    internal void NotifyCommittedValue()
    {
        if (OnValueChanged == null)
            return;

        foreach (Action<T> listener in OnValueChanged.GetInvocationList())
        {
            try
            {
                listener(_value);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }

    public void Add(T amount)
    {
        dynamic currentValue = _value;
        currentValue += amount;
        Value = Mathf.Max(0, currentValue);
    }

}
}
