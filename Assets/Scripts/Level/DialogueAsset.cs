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
public enum DialogueConditionType { DialoguePlayed, EnemyDefeated, LevelReached, ZoneCompleted }

[Serializable]
public sealed class DialogueCondition
{
    public DialogueConditionType Type;
    [Tooltip("For Dialogue Played, this conversation must have shown a line in the current New Game Plus cycle.")]
    public DialogueAsset Dialogue;
    [Tooltip("For Enemy Defeated, this enemy class must have been defeated.")]
    public EnemyClass Enemy;
    [Min(1), Tooltip("For Level Reached, both required heroes must meet this level if set. Otherwise, any party member can meet it.")]
    public int Level = 1;
    [Tooltip("For Zone Completed, this campaign zone must have been cleared.")]
    public ZoneSO Zone;
}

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
    [Tooltip("Both required heroes must be available to speak. Rest milestone conditions also apply to these heroes when both fields are set.")]
    public HeroClass RequiredHero;
    public HeroClass SecondRequiredHero;
    [Tooltip("Enable to show lines on the speaking hero's canvas while gameplay continues. Leave disabled to use the main dialogue box and pause gameplay.")]
    public bool Quip;
    [Tooltip("How often this can play: always when eligible, once per save, once per New Game Plus cycle, or after a cooldown measured in completed waves.")]
    public DialogueRepeat Repeat;
    [Min(1), Tooltip("Only used with Wave Cooldown. The number of waves that must be completed after this conversation plays before it can play again.")]
    public int CooldownWaves = 1;
    [Tooltip("All conditions must pass. An empty list allows playback whenever the trigger and other settings match. Boss Spawned and Boss Defeated ignore this list.")]
    public List<DialogueCondition> Conditions = new List<DialogueCondition>();
    [Tooltip("Exchanges play in list order. Each can have an opening and one selected reply. Self Death plays only the first eligible line immediately.")]
    public List<DialogueExchange> Exchanges = new List<DialogueExchange>();

    public bool HasPlayedInCycle(string runId, long cycle) =>
        !string.IsNullOrWhiteSpace(Id) && PlayerPrefs.HasKey(PlayedInCycleKey(runId, cycle));

    internal void MarkPlayedInCycle(string runId, long cycle)
    {
        if (HasPlayedInCycle(runId, cycle))
            return;
        PlayerPrefs.SetInt(PlayedInCycleKey(runId, cycle), 1);
        PlayerPrefs.Save();
    }

    string PlayedInCycleKey(string runId, long cycle) =>
        "dialogue.history." + runId + "." + cycle.ToString(System.Globalization.CultureInfo.InvariantCulture) + "." + Id;
}

[Serializable]
public sealed class DialogueExchange
{
    [Tooltip("The first line of this exchange. Leave its text blank for a reply-only exchange. A filled opening with an ineligible speaker skips the exchange.")]
    public AuthoredDialogueLine Opening;
    [Tooltip("Optional reply choices. One eligible reply is chosen at random. Leave the list empty for an opening-only exchange.")]
    public List<AuthoredDialogueLine> Replies = new List<AuthoredDialogueLine>();
}

public enum DialogueSpeaker
{
    None = 0,
    HeroBattlebard = (int)HeroClass.Battlebard,
    HeroCleric = (int)HeroClass.Cleric,
    HeroHerald = (int)HeroClass.Herald,
    HeroKnight = (int)HeroClass.Knight,
    HeroRanger = (int)HeroClass.Ranger,
    HeroRogue = (int)HeroClass.Rogue,
    HeroSorceress = (int)HeroClass.Sorceress,
    HeroWarden = (int)HeroClass.Warden,
    EnemyTrainingDummy = 1000 + (int)EnemyClass.TrainingDummy,
    EnemyWraith = 1000 + (int)EnemyClass.Wraith,
    EnemySkeletonSoldier = 1000 + (int)EnemyClass.SkeletonSoldier,
    EnemySkeletonArcher = 1000 + (int)EnemyClass.SkeletonArcher,
    EnemyAcolyte = 1000 + (int)EnemyClass.Acolyte,
    EnemyRevenantKing = 1000 + (int)EnemyClass.RevenantKing,
    EnemyNecromancer = 1000 + (int)EnemyClass.Necromancer,
    EnemyLich = 1000 + (int)EnemyClass.Lich,
    EnemyBoneGolem = 1000 + (int)EnemyClass.BoneGolem,
    EnemyGhoul = 1000 + (int)EnemyClass.Ghoul,
    EnemyDeathKnight = 1000 + (int)EnemyClass.DeathKnight,
    EnemySuccubus = 1000 + (int)EnemyClass.Succubus,
    EnemyPossessor = 1000 + (int)EnemyClass.Possessor,
    EnemyOverlord = 1000 + (int)EnemyClass.Overlord,
    EnemyJailer = 1000 + (int)EnemyClass.Jailer,
    EnemyWizard = 1000 + (int)EnemyClass.Wizard,
    EnemyIncubus = 1000 + (int)EnemyClass.Incubus,
    EnemySorcerer = 1000 + (int)EnemyClass.Sorcerer,
    EnemyImp = 1000 + (int)EnemyClass.Imp,
    EnemyMatron = 1000 + (int)EnemyClass.Matron,
    EnemyHellKnight = 1000 + (int)EnemyClass.HellKnight,
    EnemyFleshHarvester = 1000 + (int)EnemyClass.FleshHarvester,
    EnemyHellhound = 1000 + (int)EnemyClass.Hellhound,
    EnemySwampWitch = 1000 + (int)EnemyClass.SwampWitch,
    EnemyPlagueNymph = 1000 + (int)EnemyClass.PlagueNymph,
    EnemyPestilentCroaker = 1000 + (int)EnemyClass.PestilentCroaker,
    EnemyHollowcapSentinel = 1000 + (int)EnemyClass.HollowcapSentinel,
    EnemyFungalFey = 1000 + (int)EnemyClass.FungalFey,
    EnemyFungalHorror = 1000 + (int)EnemyClass.FungalHorror,
    EnemyRottingBehemoth = 1000 + (int)EnemyClass.RottingBehemoth,
    EnemyBogZombie = 1000 + (int)EnemyClass.BogZombie,
    EnemyDrowner = 1000 + (int)EnemyClass.Drowner,
    EnemyFungalMage = 1000 + (int)EnemyClass.FungalMage,
    EnemyFungalThrall = 1000 + (int)EnemyClass.FungalThrall,
    EnemyPlagueRat = 1000 + (int)EnemyClass.PlagueRat,
    EnemySwampHag = 1000 + (int)EnemyClass.SwampHag,
    EnemyZombieBara = 1000 + (int)EnemyClass.ZombieBara,
}

[Serializable]
public class AuthoredDialogueLine
{
    [Tooltip("Optional localization key prefix for this line. Leave blank to derive it from the conversation ID and the line's position.")]
    public string DialogueId;
    [Tooltip("Choose the hero or enemy class that speaks this line.")]
    public DialogueSpeaker SpeakerId;
    internal bool IsHero => (int)SpeakerId > 0 && (int)SpeakerId < 1000;
    [Tooltip("Show the portrait on the right side of the main dialogue box. Leave disabled to show it on the left.")]
    public bool RightPortrait;
    [HideInInspector] public bool EncounterOutro;
    [Tooltip("Optional localization key for the spoken text in the main dialogue box. Leave blank to use the line's key prefix followed by .text.")]
    public string DialogueTextKey;
    [Tooltip("Sprite shown beside the speaker's line in the main dialogue box.")]
    public Sprite DialoguePortrait;
    [TextArea, Tooltip("English line text. Used directly for quips and as the fallback in the main dialogue box. A blank line is skipped.")]
    public string DialogueText;
}
}
