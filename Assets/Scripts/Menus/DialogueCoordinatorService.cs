using System;
using System.Collections.Generic;
using OverlayHeroes.Dialogue;
using Sisus.Init;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    [Service]
    public sealed class DialogueCoordinatorService : MonoBehaviour<HeroManager>
    {
        HeroManager heroManager;
        float previousTimeScale = 1f;

        public DialogueCoordinator<Sprite> Queue { get; private set; }

        protected override void Init(HeroManager heroManager)
        {
            this.heroManager = heroManager;
            Queue = new DialogueCoordinator<Sprite>(SetPaused);
        }

        void Start()
        {
            EventBus.Subscribe(GameEvent.BossSpawned, EnqueueIntro);
            EventBus.Subscribe(GameEvent.BossDefeated, EnqueueOutro);
        }

        void OnDestroy()
        {
            EventBus.Unsubscribe(GameEvent.BossSpawned, EnqueueIntro);
            EventBus.Unsubscribe(GameEvent.BossDefeated, EnqueueOutro);
            if (Queue != null && Queue.IsActive) SetPaused(false);
        }

        void EnqueueIntro(object parameter)
        {
            LevelSO level = parameter as LevelSO;
            if (level == null || level.BossIntro == null) return;
            Queue.Enqueue(ToLine(level.BossIntro, level, "boss_intro", true));

            Dialogue reply = DialogueCoordinator<Sprite>.Select(level.HeroIntroReply,
                IsEligibleHeroReply, UnityEngine.Random.value);
            if (reply != null) Queue.Enqueue(ToLine(reply, level, "hero_reply", false));
        }

        void EnqueueOutro(object parameter)
        {
            LevelSO level = parameter as LevelSO;
            if (level == null || level.BossOutro == null) return;
            Queue.Enqueue(ToLine(level.BossOutro, level, "boss_outro", true));
        }

        bool IsEligibleHeroReply(Dialogue dialogue)
        {
            string speakerId = string.IsNullOrWhiteSpace(dialogue.SpeakerId) ? dialogue.TalkerName : dialogue.SpeakerId;
            string className = speakerId.StartsWith("hero.", StringComparison.OrdinalIgnoreCase)
                ? speakerId.Substring("hero.".Length) : speakerId;
            return Enum.TryParse(className, true, out HeroClass heroClass) && heroManager.IsHeroInParty(heroClass);
        }

        DialogueLine<Sprite> ToLine(Dialogue dialogue, LevelSO level, string role, bool isRight)
        {
            string scope = string.IsNullOrWhiteSpace(dialogue.DialogueId)
                ? $"dialogue.{KeyPart(level.LevelId)}.{role}"
                : dialogue.DialogueId;
            string speakerKey = string.IsNullOrWhiteSpace(dialogue.TalkerNameKey) ? scope + ".speaker" : dialogue.TalkerNameKey;
            string textKey = string.IsNullOrWhiteSpace(dialogue.DialogueTextKey) ? scope + ".text" : dialogue.DialogueTextKey;
            return new DialogueLine<Sprite>(
                new LocalizedText(speakerKey, dialogue.TalkerName),
                new LocalizedText(textKey, dialogue.DialogueText), dialogue.DialoguePortrait, isRight);
        }

        static string KeyPart(string value) => string.IsNullOrWhiteSpace(value)
            ? "unkeyed" : value.Trim().ToLowerInvariant().Replace(' ', '_');

        void SetPaused(bool paused)
        {
            if (paused)
            {
                if (Time.timeScale > 0f) previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
            else
                Time.timeScale = previousTimeScale;
        }
    }

    [CreateAssetMenu(fileName = "English Localization", menuName = "Localization/English Catalog")]
    public sealed class EnglishLocalizationCatalog : ScriptableObject
    {
        [Serializable] public struct Entry { public string key; [TextArea] public string value; }
        [SerializeField] List<Entry> entries = new List<Entry>();

        public string Resolve(LocalizedText text)
        {
            foreach (Entry entry in entries)
                if (string.Equals(entry.key, text.Key, StringComparison.Ordinal)) return entry.value;
            return text.EnglishFallback;
        }
    }
}
