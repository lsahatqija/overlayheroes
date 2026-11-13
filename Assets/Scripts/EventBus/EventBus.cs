using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace OverlayHeroes.Runtime
{

public static class EventBus
{
    private static Dictionary<GameEvent, Action<object>> eventDictionary = new Dictionary<GameEvent, Action<object>>();

    public static void Subscribe(GameEvent eventType, Action<object> listener)
    {
        if (eventDictionary.TryGetValue(eventType, out Action<object> thisEvent))
        {
            thisEvent += listener;
            eventDictionary[eventType] = thisEvent;
        }
        else
        {
            eventDictionary.Add(eventType, listener);
        }
    }

    public static void Unsubscribe(GameEvent eventType, Action<object> listener)
    {
        if (eventDictionary.TryGetValue(eventType, out Action<object> thisEvent))
        {
            thisEvent -= listener;
            if (thisEvent == null)
            {
                eventDictionary.Remove(eventType);
            }
            else
            {
                eventDictionary[eventType] = thisEvent;
            }
        }
    }

    public static void Publish(GameEvent eventType, object parameter = null)
    {
        if (eventDictionary.TryGetValue(eventType, out Action<object> thisEvent))
        {
            thisEvent.Invoke(parameter);
        }
    }
}


public enum GameEvent
{
    HeroRecruited,
    HeroLeveledUp,
    ItemEquipped,
    ConsumableUsed,

    // Combat events
    HeroDamaged,
    HeroHealed,
    HeroDied,
    HeroPartyWiped,
    HeroInspect,

    EnemySpawned,
    EnemyHealed,
    EnemyDamaged,
    EnemyDefeated,
    EnemyPartyWiped,
    EnemyPartySpawned,
    BossSpawned,
    BossDefeated,

    DamageEvent,

    // Status Effects
    BuffApplied,
    StatusEffectApplied,
    StatusEffectActivated,
    StatusEffectExpired,

    // Game
    GameStarted,
    WaveCompleted,
    LevelCompleted,
    ZoneCompleted,
    GameOver,
    GameStateChanged,

    // Tarot
    TarotCardEquipped,
    TarotCardUnequipped,
    TarotCardInspect,

    // Settings
    ToggleGameVisibility,
    CharacterSizeChanged,
    DialogueToggled,
    QuipsToggled,

    // Economy
    ExperiencePointsChanged,
    GoldChanged,
}
}
