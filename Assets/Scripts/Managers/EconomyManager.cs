using Sisus.Init;
using System;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

[Service]
public class EconomyManager : MonoBehaviour<GameSettings>
{
    GameSettings m_GameSettings;

    public ActionStat<int> Gold { get; private set; } = new ActionStat<int>();
    public ActionStat<int> ExperiencePoints { get; private set; } = new ActionStat<int>();
    public float ExperienceScaling { get; private set; } = 1f;

    protected override void Init(GameSettings argument)
    {
        m_GameSettings = argument;
    }

    public void InitializeEconomyManager()
    {
        // Initialize economy-related data here

        // Load saved gold and experience points from  other persistent storage
        Gold.Value = 0;
        ExperiencePoints.Value = 0;

        // Subscribe to relevant events
        EventBus.Subscribe(GameEvent.EnemyDefeated, EarnExperience);
    }

    public void SetExperienceScaling(float scaling)
    {
        ExperienceScaling = scaling;
    }

    public void AddGold(int amount)
    {
        Gold.Add(amount);
        EventBus.Publish(GameEvent.GoldChanged, Gold);
    }

    public void EarnExperience(object parameter)
    {
        DamageInfo damageInfo = parameter as DamageInfo;

        if (damageInfo == null || damageInfo.Attacker == null || !(damageInfo.Attacker is Hero))
            return;
        ExperiencePoints.Add((int)(damageInfo.Target.xpValue * ExperienceScaling));

        EventBus.Publish(GameEvent.ExperiencePointsChanged, ExperiencePoints);
    }

    public void SpendExperience(int amount)
    {
        if (ExperiencePoints.Value >= amount)
        {
            ExperiencePoints.Add(-amount);
            EventBus.Publish(GameEvent.ExperiencePointsChanged, ExperiencePoints);
        }
        else
        {
            Logging.Instance.Log("Not enough experience points to spend.", LoggingLevel.Verbose);
        }
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe(GameEvent.EnemyDefeated, EarnExperience);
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
