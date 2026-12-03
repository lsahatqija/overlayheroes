using System;
using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
public enum DialogueTrigger
{
    BossSpawned, BossDefeated, Rest,
    EnemyKill, HeroDeath, HeroAscending, SelfAscending, SelfDeath
}
public enum RestDialogueContext { AnyWave, OrdinaryWave, BossWave }
public enum DialogueMode { Off, Quips, Full }
public enum DialogueRepeat { Always, OncePerSave, OncePerCycle, WaveCooldown }

[CreateAssetMenu(fileName = "Dialogue", menuName = "Overlay Heroes/Dialogue")]
public sealed class DialogueAsset : ScriptableObject
{
    [Tooltip("Enable to make this conversation available for playback.")]
    public bool IsActive;
    [Tooltip("Unique, stable ID used to track repeat limits across saves.")]
    public string Id;
    [Tooltip("When this can play. Enemy Kill is spoken by the hero who landed the kill. Hero Death and Hero Ascending are reactions by other heroes. Self Death and Self Ascending are spoken by the affected hero. These five triggers require Quip.")]
    public DialogueTrigger Trigger;
    [Tooltip("For kill, death, and Ascending quips, optionally require this class as the killer, fallen hero, or ascending hero. None allows any class.")]
    public HeroClass TriggerHero;
    [Tooltip("Enable to require this asset in the level's Conversations list. Leave disabled to allow it in any level when its other conditions match.")]
    public bool RequireLevelReference;
    [Tooltip("Only used with the Rest trigger. Any Wave allows either wave type. Ordinary Wave and Boss Wave require that type of wave to have just been completed.")]
    public RestDialogueContext RestAfter;
    [Tooltip("Enable to show lines on the speaking hero's canvas while gameplay continues. Leave disabled to use the main dialogue box and pause gameplay.")]
    public bool Quip;
    [Tooltip("How often this can play: always when eligible, once per save, once per New Game Plus cycle, or after a cooldown measured in completed waves.")]
    public DialogueRepeat Repeat;
    [Min(1), Tooltip("Only used with Wave Cooldown. The number of waves that must be completed after this conversation plays before it can play again.")]
    public int CooldownWaves = 1;
    [Tooltip("Exchanges play in list order. Each can have an opening and one selected reply. Self Death plays only the first eligible line immediately.")]
    public List<DialogueExchange> Exchanges = new List<DialogueExchange>();
}

[Serializable]
public sealed class DialogueExchange
{
    [Tooltip("The first line of this exchange. Leave its text blank for a reply-only exchange. A filled opening with an ineligible speaker skips the exchange.")]
    public AuthoredDialogueLine Opening;
    [Tooltip("Optional reply choices. One eligible reply is chosen at random. Leave the list empty for an opening-only exchange.")]
    public List<AuthoredDialogueLine> Replies = new List<AuthoredDialogueLine>();
}

[Serializable]
public class AuthoredDialogueLine
{
    [Tooltip("Optional localization key prefix for this line. Leave blank to derive it from the conversation ID and the line's position.")]
    public string DialogueId;
    [Tooltip("Hero class such as hero.knight, or the EnemyClass from the speaker's enemy data.")]
    public string SpeakerId;
    [Tooltip("Enable for a hero speaker. A matching living hero must be in the active party. Quips require a hero speaker.")]
    public bool IsHero;
    [Tooltip("Show the portrait on the right side of the main dialogue box. Leave disabled to show it on the left.")]
    public bool RightPortrait;
    [HideInInspector] public bool EncounterOutro;
    [Tooltip("Optional localization key for the speaker name in the main dialogue box. Leave blank to use the line's key prefix followed by .speaker.")]
    public string TalkerNameKey;
    [Tooltip("Optional localization key for the spoken text in the main dialogue box. Leave blank to use the line's key prefix followed by .text.")]
    public string DialogueTextKey;
    [Tooltip("English speaker name shown in the main dialogue box when no localized name is found.")]
    public string TalkerName;
    [Tooltip("Sprite shown beside the speaker's line in the main dialogue box.")]
    public Sprite DialoguePortrait;
    [TextArea, Tooltip("English line text. Used directly for quips and as the fallback in the main dialogue box. A blank line is skipped.")]
    public string DialogueText;
}
}
