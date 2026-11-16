using Sisus.Init;
using System;
using UnityEngine;
using OverlayHeroes.Progression;

namespace OverlayHeroes.Runtime
{

[Service]
public class EconomyManager : MonoBehaviour<GameSettings>
{
    GameSettings m_GameSettings;

    public ActionStat<int> Gold { get; private set; } = new ActionStat<int>();
    public ActionStat<long> Essence { get; private set; } = new ActionStat<long>();
    [Obsolete("Use Essence.")]
    public ActionStat<long> ExperiencePoints => Essence;
    public float EssenceScaling { get; private set; } = 1f;
    IDisposable enemyDefeatedSubscription;

    protected override void Init(GameSettings argument)
    {
        m_GameSettings = argument;
    }

    public void InitializeEconomyManager()
    {
        // Initialize economy-related data here

        // Load saved gold and Essence from persistent storage.
        Gold.Value = 0;
        Essence.Value = 0;

        // Subscribe to relevant events
        enemyDefeatedSubscription = CombatEvents.EnemyDefeated.Subscribe(EarnEssence);
    }

    public void SetEssenceScaling(float scaling)
    {
        EssenceScaling = scaling;
    }

    public void AddGold(int amount)
    {
        Gold.Add(amount);
        EventBus.Publish(GameEvent.GoldChanged, Gold);
    }

    public void EarnEssence(DamageInfo damageInfo)
    {
        if (damageInfo == null || damageInfo.Attacker == null || !(damageInfo.Attacker is Hero))
            return;
        var wallet = new EssenceWallet(Essence.Value);
        wallet.Earn((long)(damageInfo.Target.essenceValue * EssenceScaling));
        Essence.Value = wallet.Balance;

        EventBus.Publish(GameEvent.EssenceChanged, Essence);
    }

    public bool TrySpendEssence(long amount)
    {
        var wallet = new EssenceWallet(Essence.Value);
        if (wallet.TrySpend(amount))
        {
            Essence.Value = wallet.Balance;
            EventBus.Publish(GameEvent.EssenceChanged, Essence);
            return true;
        }

        Logging.Instance.Log("Not enough Essence to spend.", LoggingLevel.Verbose);
        return false;
    }

    public bool TryLevelUp(Hero hero)
    {
        if (hero == null || !hero.CanLevelUp || !TrySpendEssence(hero.requiredEssence))
            return false;
        hero.ApplyLevelUp();
        return true;
    }

    [Obsolete("Use TrySpendEssence.")]
    public void SpendExperience(int amount) => TrySpendEssence(amount);

    private void OnDestroy()
    {
        enemyDefeatedSubscription?.Dispose();
    }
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
    public void Add(T amount)
    {
        dynamic currentValue = _value;
        currentValue += amount;
        Value = Mathf.Max(0, currentValue);
    }

}
}
