using System;
using System.Collections.Generic;
using OverlayHeroes.Dialogue;
using Sisus.Init;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    public sealed class DialogueCoordinatorService : MonoBehaviour, IInitializable<HeroManager>
    {
        HeroManager heroManager;
        DialogueAsset[] catalog;
        EnemyData[] enemyCatalog;
        IDisposable lineSubscription;
        IDisposable modeSubscription;
        float lineSecondsRemaining;
        int lineStartedFrame;
        int completedWaves;
        float quipSecondsRemaining;
        readonly Queue<(Hero Speaker, string Text, Action OnShown)> quips = new Queue<(Hero, string, Action)>();

        public DialogueCoordinator<Sprite> Queue { get; private set; }
        internal bool BlocksGameplay { get; private set; }
        internal string RunId { get; set; }

        void Awake() => InitializeViewState();

        public void Init(HeroManager heroManager)
        {
            InitializeViewState();
            this.heroManager = heroManager;
            heroManager.DialogueCoordinator = this;
        }

        void InitializeViewState()
        {
            if (Queue != null)
                return;

            catalog = Array.FindAll(Resources.LoadAll<DialogueAsset>("Dialogue"), asset => asset.IsActive);
            enemyCatalog = Resources.LoadAll<EnemyData>("EnemyData");
            completedWaves = PlayerPrefs.GetInt("dialogue.completedWaves");
            Queue = new DialogueCoordinator<Sprite>(blocked => BlocksGameplay = blocked);
            lineSubscription = Queue.CurrentChanged.Subscribe(_ =>
            {
                lineSecondsRemaining = Constants.DIALOGUE_LINE_SECONDS;
                lineStartedFrame = Time.frameCount;
            });
        }

        void OnEnable() => modeSubscription = RuntimeEvents.DialogueModeChanged.Subscribe(ApplyMode);

        void Update()
        {
            quipSecondsRemaining = Mathf.Max(0f, quipSecondsRemaining - Time.unscaledDeltaTime);
            if (quipSecondsRemaining <= 0f)
                PlayNextQuip();
            if (lineStartedFrame != Time.frameCount)
                AdvanceDialogue(Time.unscaledDeltaTime);
        }

        void AdvanceDialogue(float elapsed)
        {
            if (!BlocksGameplay)
                return;
            lineSecondsRemaining -= elapsed;
            if (lineSecondsRemaining <= 0f)
                Queue.Advance();
        }

        void OnDisable()
        {
            modeSubscription?.Dispose();
            Cancel();
        }

        void OnDestroy() => lineSubscription?.Dispose();

        void ApplyMode(DialogueMode mode)
        {
            if (mode != DialogueMode.Full)
                Queue?.Skip();
            if (mode == DialogueMode.Off)
                ClearQuips();
        }

        internal void Cancel()
        {
            if (BlocksGameplay)
                Queue.Skip();
            ClearQuips();
        }

        void ClearQuips()
        {
            quips.Clear();
            quipSecondsRemaining = 0f;
            if (heroManager == null || heroManager.GetHeroParty() == null)
                return;
            foreach (Hero hero in heroManager.GetHeroParty())
                if (hero != null)
                    hero.ClearQuip();
        }

        void PlayNextQuip()
        {
            while (quips.Count > 0)
            {
                var (speaker, text, onShown) = quips.Dequeue();
                if (speaker == null || !speaker.IsAlive || !speaker.ShowQuip(text))
                    continue;
                quipSecondsRemaining = Constants.QUIP_SECONDS;
                onShown();
                return;
            }
        }

        internal void RecordCompletedWave()
        {
            PlayerPrefs.SetInt("dialogue.completedWaves", ++completedWaves);
            PlayerPrefs.Save();
        }

        internal bool Play(LevelSO level, DialogueTrigger trigger, long cycle, IReadOnlyList<Enemy> enemies = null,
            RestDialogueContext restAfter = RestDialogueContext.AnyWave, Hero triggerHero = null)
        {
            DialogueMode mode = GameSettings.CurrentDialogueMode;
            if (!isActiveAndEnabled || mode == DialogueMode.Off)
                return false;

            var assets = new HashSet<DialogueAsset>(catalog);
            if (level != null)
                assets.UnionWith(level.Conversations);
            var eligible = new List<(DialogueAsset Asset, string Key, List<DialogueLine<Sprite>> Lines,
                List<(Hero Speaker, string Text)> Quips)>();
            foreach (DialogueAsset entry in assets)
            {
                if (entry == null || !entry.IsActive || string.IsNullOrWhiteSpace(entry.Id) ||
                    entry.Trigger != trigger || (!entry.Quip && mode != DialogueMode.Full))
                    continue;
                if (triggerHero != null && (!entry.Quip ||
                    (entry.TriggerHero != HeroClass.None && entry.TriggerHero != triggerHero.GetHeroData().HeroClass)))
                    continue;
                if (entry.RequireLevelReference && (level == null || !level.Conversations.Contains(entry)))
                    continue;
                if (trigger == DialogueTrigger.Rest && entry.RestAfter != RestDialogueContext.AnyWave &&
                    entry.RestAfter != restAfter)
                    continue;
                Hero firstHero = entry.RequiredHero == HeroClass.None ? null : FindPartyHero(entry.RequiredHero);
                Hero secondHero = entry.SecondRequiredHero == HeroClass.None ? null : FindPartyHero(entry.SecondRequiredHero);
                if ((entry.RequiredHero != HeroClass.None && firstHero == null) ||
                    (entry.SecondRequiredHero != HeroClass.None && secondHero == null))
                    continue;
                if (trigger != DialogueTrigger.BossSpawned && trigger != DialogueTrigger.BossDefeated &&
                    !ConditionsMet(entry, cycle, firstHero, secondHero))
                    continue;

                string key = "dialogue.played." + entry.Id;
                if (entry.Repeat == DialogueRepeat.OncePerCycle)
                    key += ".cycle." + cycle.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (!CanPlay(entry, key))
                    continue;

                var lines = new List<DialogueLine<Sprite>>();
                var candidateQuips = new List<(Hero Speaker, string Text)>();
                for (int exchangeIndex = 0; exchangeIndex < entry.Exchanges.Count; exchangeIndex++)
                {
                    DialogueExchange exchange = entry.Exchanges[exchangeIndex];
                    if (exchange.Opening != null && !string.IsNullOrWhiteSpace(exchange.Opening.DialogueText) &&
                        !Eligible(exchange.Opening))
                        continue;
                    AddLine(exchange.Opening, $"{exchangeIndex}.opening");
                    AuthoredDialogueLine reply = DialogueCoordinator<Sprite>.Select(exchange.Replies, Eligible, UnityEngine.Random.value);
                    if (reply != null)
                        AddLine(reply, $"{exchangeIndex}.reply.{exchange.Replies.IndexOf(reply)}");
                }

                if (lines.Count > 0 || candidateQuips.Count > 0)
                    eligible.Add((entry, key, lines, candidateQuips));

                bool Eligible(AuthoredDialogueLine line) => line != null && !string.IsNullOrWhiteSpace(line.DialogueText) &&
                    (line.IsHero ? FindSpeaker(line, trigger, triggerHero) != null : !entry.Quip && EnemyCanSpeak(line));

                bool EnemyCanSpeak(AuthoredDialogueLine line)
                {
                    if (!TryGetEnemyClass(line, out EnemyClass enemyClass))
                        return false;
                    if (trigger == DialogueTrigger.BossDefeated)
                        return line.EncounterOutro;
                    if (enemies == null)
                        return false;
                    foreach (Enemy enemy in enemies)
                        if (enemy != null && enemy.IsAlive &&
                            enemy.GetEnemyData().EnemyClass == enemyClass)
                            return true;
                    return false;
                }

                void AddLine(AuthoredDialogueLine line, string position)
                {
                    if (!Eligible(line))
                        return;
                    if (entry.Quip)
                    {
                        candidateQuips.Add((FindSpeaker(line, trigger, triggerHero), line.DialogueText));
                    }
                    else
                        lines.Add(ToLine(line, entry.Id, position, FindSpeaker(line, trigger, triggerHero)));
                }
            }
            if (eligible.Count == 0)
                return false;
            var selected = eligible[UnityEngine.Random.Range(0, eligible.Count)];
            string runId = RunId;
            RecordPlay(selected.Asset, selected.Key);
            if (trigger == DialogueTrigger.SelfDeath)
            {
                if (!triggerHero.ShowQuip(selected.Quips[0].Text))
                    return false;
                selected.Asset.MarkPlayedInCycle(runId, cycle);
                return true;
            }
            void MarkShown() => selected.Asset.MarkPlayedInCycle(runId, cycle);
            Queue.EnqueueRange(selected.Lines, MarkShown);
            foreach (var quip in selected.Quips)
                quips.Enqueue((quip.Speaker, quip.Text, MarkShown));
            if (quipSecondsRemaining <= 0f)
                PlayNextQuip();
            return true;
        }

        bool ConditionsMet(DialogueAsset entry, long cycle, Hero firstHero, Hero secondHero)
        {
            bool requiresPair = firstHero != null && secondHero != null;
            foreach (DialogueCondition condition in entry.Conditions)
            {
                if (condition == null)
                    return false;
                bool met = condition.Type switch
                {
                    DialogueConditionType.DialoguePlayed =>
                        condition.Dialogue != null && condition.Dialogue.HasPlayedInCycle(RunId, cycle),
                    DialogueConditionType.EnemyDefeated =>
                        condition.Enemy != EnemyClass.None && MilestoneMet(EnemyDefeatKey(condition.Enemy)),
                    DialogueConditionType.LevelReached => requiresPair
                        ? firstHero.currentLevel.Value >= Mathf.Max(1, condition.Level) &&
                          secondHero.currentLevel.Value >= Mathf.Max(1, condition.Level)
                        : PartyReachedLevel(Mathf.Max(1, condition.Level)),
                    DialogueConditionType.ZoneCompleted =>
                        condition.Zone != null && MilestoneMet(ZoneCompletionKey(condition.Zone)),
                    _ => false
                };
                if (!met)
                    return false;
            }
            return true;

            bool MilestoneMet(string key) => PlayerPrefs.HasKey(requiresPair
                ? PairMilestoneKey(key, RunId, entry.RequiredHero, entry.SecondRequiredHero)
                : key);
        }

        bool PartyReachedLevel(int level)
        {
            var party = heroManager?.GetHeroParty();
            if (party == null)
                return false;
            foreach (Hero hero in party)
                if (hero != null && hero.currentLevel.Value >= level)
                    return true;
            return false;
        }

        internal static void RecordEnemyDefeat(EnemyClass enemy, string runId, IReadOnlyList<Hero> party) =>
            RecordMilestone(EnemyDefeatKey(enemy), runId, party);

        internal static void RecordZoneCompletion(ZoneSO zone, string runId, IReadOnlyList<Hero> party) =>
            RecordMilestone(ZoneCompletionKey(zone), runId, party);

        static string EnemyDefeatKey(EnemyClass enemy) => "dialogue.enemyDefeated." + (int)enemy;
        static string ZoneCompletionKey(ZoneSO zone) => "dialogue.zoneCompleted." + zone.name;

        static string PairMilestoneKey(string key, string runId, HeroClass first, HeroClass second) =>
            FormattableString.Invariant($"{key}.pair.{runId}.{Math.Min((int)first, (int)second)}.{Math.Max((int)first, (int)second)}");

        static void RecordMilestone(string key, string runId, IReadOnlyList<Hero> party)
        {
            bool changed = Mark(key);
            for (int first = 0; first < party.Count; first++)
            {
                Hero firstHero = party[first];
                if (firstHero == null || !firstHero.IsAlive || !firstHero.isActiveAndEnabled)
                    continue;
                for (int second = first + 1; second < party.Count; second++)
                {
                    Hero secondHero = party[second];
                    if (secondHero == null || !secondHero.IsAlive || !secondHero.isActiveAndEnabled)
                        continue;
                    changed |= Mark(PairMilestoneKey(key, runId,
                        firstHero.GetHeroData().HeroClass, secondHero.GetHeroData().HeroClass));
                }
            }
            if (changed)
                PlayerPrefs.Save();

            static bool Mark(string milestone)
            {
                if (PlayerPrefs.HasKey(milestone))
                    return false;
                PlayerPrefs.SetInt(milestone, 1);
                return true;
            }
        }

        bool CanPlay(DialogueAsset entry, string key)
        {
            if (entry.Repeat == DialogueRepeat.OncePerSave || entry.Repeat == DialogueRepeat.OncePerCycle)
                return !PlayerPrefs.HasKey(key);
            if (entry.Repeat == DialogueRepeat.WaveCooldown)
                return !PlayerPrefs.HasKey(key) ||
                    completedWaves - PlayerPrefs.GetInt(key) >= Mathf.Max(1, entry.CooldownWaves);
            return true;
        }

        void RecordPlay(DialogueAsset entry, string key)
        {
            switch (entry.Repeat)
            {
                case DialogueRepeat.OncePerSave:
                case DialogueRepeat.OncePerCycle:
                    PlayerPrefs.SetInt(key, 1);
                    PlayerPrefs.Save();
                    break;
                case DialogueRepeat.WaveCooldown:
                    PlayerPrefs.SetInt(key, completedWaves);
                    PlayerPrefs.Save();
                    break;
            }
        }

        Hero FindSpeaker(AuthoredDialogueLine line, DialogueTrigger trigger, Hero triggerHero)
        {
            if (!line.IsHero)
                return null;
            HeroClass heroClass = (HeroClass)line.SpeakerId;
            if (trigger == DialogueTrigger.EnemyKill || trigger == DialogueTrigger.SelfAscending ||
                trigger == DialogueTrigger.SelfDeath)
            {
                return triggerHero != null && triggerHero.isActiveAndEnabled &&
                    (triggerHero.IsAlive || trigger == DialogueTrigger.SelfDeath) &&
                    triggerHero.GetHeroData().HeroClass == heroClass ? triggerHero : null;
            }
            return FindPartyHero(heroClass, triggerHero);
        }

        Hero FindPartyHero(HeroClass heroClass, Hero excludedHero = null)
        {
            foreach (Hero hero in heroManager.GetHeroParty())
                if (hero != null && hero != excludedHero && hero.IsAlive && hero.isActiveAndEnabled && hero.GetHeroData().HeroClass == heroClass)
                    return hero;
            return null;
        }

        static bool TryGetEnemyClass(AuthoredDialogueLine line, out EnemyClass enemyClass)
        {
            enemyClass = (EnemyClass)((int)line.SpeakerId - 1000);
            return enemyClass != EnemyClass.None && Enum.IsDefined(typeof(EnemyClass), enemyClass);
        }

        DialogueLine<Sprite> ToLine(AuthoredDialogueLine line, string entryId, string position, Hero hero)
        {
            string scope = string.IsNullOrWhiteSpace(line.DialogueId) ? $"dialogue.{entryId}.{position}" : line.DialogueId;
            string text = string.IsNullOrWhiteSpace(line.DialogueTextKey) ? scope + ".text" : line.DialogueTextKey;
            string speaker;
            string speakerName;
            if (hero != null)
            {
                HeroData data = hero.GetHeroData();
                speaker = $"hero.{data.HeroClass.ToString().ToLowerInvariant()}.name";
                speakerName = data.HeroName;
            }
            else
            {
                TryGetEnemyClass(line, out EnemyClass enemyClass);
                EnemyData data = Array.Find(enemyCatalog, enemy => enemy.EnemyClass == enemyClass);
                speaker = $"enemy.{enemyClass.ToString().ToLowerInvariant()}.name";
                speakerName = data != null ? data.EnemyName : enemyClass.ToString();
            }
            return new DialogueLine<Sprite>(new LocalizedText(speaker, speakerName),
                new LocalizedText(text, line.DialogueText), line.DialoguePortrait, line.RightPortrait);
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
