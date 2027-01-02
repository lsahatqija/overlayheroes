using System;
using System.Collections.Generic;
using OverlayHeroes.Loadouts;

namespace OverlayHeroes.Runtime
{
    [Serializable]
    internal sealed class TarotCollectionSave
    {
        internal const int CurrentVersion = 1;
        public int version;
        public TarotCardProgress[] cards;
        public HeroClass[] recruitedHeroes;
        public int highestHeroLevel;
    }

    [Serializable]
    internal sealed class TarotCardProgress
    {
        public string cardId;
        // Zero represents a locked card that can still accumulate unlock progress.
        public int rank;
        public TarotMilestoneCounter[] counters;
    }

    [Serializable]
    internal sealed class TarotMilestoneCounter
    {
        public string milestoneId;
        public long count;
    }

    internal sealed class TarotWaveClear
    {
        internal Guid Id { get; }
        internal long Dodges { get; set; }
        internal long EnemyKills { get; private set; }
        internal long CriticalHits { get; set; }
        internal long PhysicalHitsSurvived { get; set; }
        internal long EffectiveAllyHeals { get; set; }
        internal bool EnemyCriticalHit { get; set; }
        internal bool HeroDied { get; set; }
        internal double CombatSeconds { get; set; }
        internal int Survivors { get; set; }
        internal bool AllStartingHeroesSurvived { get; set; }
        internal float LowestStartingHeroHealth { get; set; }
        internal float LowestSurvivorHealth { get; set; }
        internal bool ClearedFirstAdventureZone { get; set; }
        internal bool EnteredAdventureNewGamePlus { get; set; }
        internal bool StartedInAdventureNewGamePlus { get; set; }

        internal HashSet<DamageObject> DamageEvents { get; } = new HashSet<DamageObject>();
        internal HashSet<HealInfo> HealingEvents { get; } = new HashSet<HealInfo>();
        internal HashSet<StatusEffectType> HarmfulStatuses { get; } = new HashSet<StatusEffectType>();
        internal Dictionary<DamageType, long> TypedHits { get; } = new Dictionary<DamageType, long>();
        private readonly Dictionary<EnemyTags, long> taggedKills;

        internal TarotWaveClear(Guid id, long dodges, IReadOnlyDictionary<EnemyTags, long> taggedKills)
        {
            Id = id;
            Dodges = dodges;
            this.taggedKills = taggedKills == null
                ? new Dictionary<EnemyTags, long>()
                : new Dictionary<EnemyTags, long>(taggedKills);
        }

        internal void RecordEnemyDefeat(IEnumerable<EnemyTags> tags)
        {
            EnemyKills++;
            RecordTags(taggedKills, tags);
        }

        internal void RecordHeroHit(DamageType type, bool critical)
        {
            TypedHits[type] = TypedHits.TryGetValue(type, out long hits) ? hits + 1 : 1;
            if (critical)
                CriticalHits++;
        }

        internal long GetCredit(TarotMilestone milestone) => milestone.Metric switch
        {
            TarotMilestoneMetric.WaveClears => 1,
            TarotMilestoneMetric.Dodges => Dodges,
            TarotMilestoneMetric.TypedHits => TypedHits.TryGetValue(milestone.DamageType.Value, out long hits) ? hits : 0,
            TarotMilestoneMetric.AllStartingHeroesAboveHealth =>
                Credit(AllStartingHeroesSurvived && LowestStartingHeroHealth > milestone.ConditionThreshold),
            TarotMilestoneMetric.SurvivorBelowHealth =>
                Credit(Survivors > 0 && LowestSurvivorHealth < milestone.ConditionThreshold),
            TarotMilestoneMetric.DeathlessWaveClears => Credit(!HeroDied),
            TarotMilestoneMetric.WaveClearsWithMinimumSurvivors => Credit(Survivors >= milestone.ConditionThreshold),
            TarotMilestoneMetric.WaveClearsWithExactSurvivors => Credit(Survivors == milestone.ConditionThreshold),
            TarotMilestoneMetric.WaveClearsWithinTime => Credit(CombatSeconds <= milestone.ConditionThreshold),
            TarotMilestoneMetric.EnemyPhysicalHitsSurvived => PhysicalHitsSurvived,
            TarotMilestoneMetric.CriticalHits => CriticalHits,
            TarotMilestoneMetric.WaveClearsWithEnemyCritical => Credit(EnemyCriticalHit),
            TarotMilestoneMetric.DeathlessWaveClearsWithLowHealth =>
                Credit(AllStartingHeroesSurvived && !HeroDied && LowestSurvivorHealth < milestone.ConditionThreshold),
            TarotMilestoneMetric.TaggedEnemyKills =>
                taggedKills.TryGetValue(milestone.EnemyTag.Value, out long kills) ? kills : 0,
            TarotMilestoneMetric.WaveClearsAtLeastTime => Credit(CombatSeconds >= milestone.ConditionThreshold),
            TarotMilestoneMetric.EffectiveAllyHealsReceived => EffectiveAllyHeals,
            TarotMilestoneMetric.WaveClearsWithHarmfulStatusTypes => Credit(HarmfulStatuses.Count >= milestone.ConditionThreshold),
            TarotMilestoneMetric.ZonesCleared => Credit(ClearedFirstAdventureZone),
            TarotMilestoneMetric.EnemyKills => EnemyKills,
            TarotMilestoneMetric.EnteredNewGamePlus => Credit(EnteredAdventureNewGamePlus),
            TarotMilestoneMetric.NewGamePlusWaveClears => Credit(StartedInAdventureNewGamePlus),
            _ => 0
        };

        private static long Credit(bool qualifies) => qualifies ? 1 : 0;

        internal static void RecordTags(Dictionary<EnemyTags, long> counts, IEnumerable<EnemyTags> tags)
        {
            if (tags == null) return;
            foreach (EnemyTags tag in new HashSet<EnemyTags>(tags))
                counts[tag] = counts.TryGetValue(tag, out long count) ? count + 1 : 1;
        }
    }

    internal sealed class TarotCollectionStore
    {
        private readonly PlayerSaveFile file;

        internal TarotCollectionStore(string path = null)
        {
            file = new PlayerSaveFile(path);
        }

        internal bool TryLoad(out TarotCollectionSave collection)
        {
            collection = null;
            if (!file.TryRead(out PlayerSave profile))
                return false;

            collection = GetCollection(profile);
            return true;
        }

        internal static TarotCollectionSave GetCollection(PlayerSave profile) =>
            profile.tarot.Length == 1 ? profile.tarot[0] : new TarotCollectionSave
            {
                version = TarotCollectionSave.CurrentVersion,
                cards = Array.Empty<TarotCardProgress>()
            };

        internal static TarotCardProgress FindCard(TarotCollectionSave collection, string id) =>
            Array.Find(collection.cards, card => card.cardId == id);

        internal static long GetCount(TarotCardProgress progress, TarotMilestoneMetric metric) =>
            FindCounter(progress, metric.ToString())?.count ?? 0;

        internal static long GetCount(TarotCardProgress progress, TarotMilestone milestone, bool unlocking = false) =>
            FindCounter(progress, CounterId(milestone, unlocking))?.count ?? 0;

        private static string CounterId(TarotMilestone milestone, bool unlocking)
        {
            string condition = milestone.EnemyTag?.ToString() ?? milestone.DamageType?.ToString();
            string id = condition == null ? milestone.Metric.ToString() : $"{milestone.Metric}.{condition}";
            // Preserve the existing WaveClears key used by The Fool's unlock.
            return unlocking && milestone.Metric != TarotMilestoneMetric.WaveClears ? $"{id}.Unlock" : id;
        }

        private static TarotMilestoneCounter FindCounter(TarotCardProgress progress, string id) =>
            progress == null ? null : Array.Find(progress.counters, counter => counter.milestoneId == id);

        internal static void SettleWaveClears(PlayerSave profile, CampaignRunSave campaign,
            IReadOnlyList<TarotDefinition> cards, List<TarotWaveClear> clears,
            List<(TarotDefinition Card, int PreviousRank, int Rank)> changes,
            IEnumerable<HeroClass> recruited = null, int highestHeroLevel = 0)
        {
            TarotCollectionSave collection = GetCollection(profile);
            foreach (TarotDefinition card in cards)
                changes.Add((card, FindCard(collection, card.Id)?.rank ?? 0, 0));
            // The checkpoint and its award cursor are written in the same file replacement.
            // If the same batch is retried, resume after its last committed encounter.
            int lastSettled = clears.FindIndex(clear => clear.Id.ToString("N") == campaign.lastTarotEncounter);
            var seen = new HashSet<Guid>();
            for (int index = 0; index < clears.Count; index++)
            {
                var clear = clears[index];
                if (!seen.Add(clear.Id) || index <= lastSettled)
                    continue;
                foreach (TarotDefinition card in cards)
                    ApplyWaveClear(collection, card, clear);
                campaign.lastTarotEncounter = clear.Id.ToString("N");
            }
            if (recruited != null)
            {
                var heroes = new HashSet<HeroClass>(collection.recruitedHeroes ?? Array.Empty<HeroClass>());
                heroes.UnionWith(recruited);
                collection.recruitedHeroes = new List<HeroClass>(heroes).ToArray();
            }

            collection.highestHeroLevel = Math.Max(collection.highestHeroLevel, highestHeroLevel);
            foreach (TarotDefinition card in cards)
            {
                TarotMilestone unlock = card.Unlock;
                if (FindCard(collection, card.Id)?.rank > 0)
                    continue;

                long achieved = unlock.Metric switch
                {
                    TarotMilestoneMetric.HeroLevelReached => collection.highestHeroLevel,
                    TarotMilestoneMetric.DistinctHeroesRecruited => collection.recruitedHeroes?.Length ?? 0,
                    _ => 0
                };
                ApplyCredit(collection, card, unlock, true, achieved - GetCount(FindCard(collection, card.Id), unlock, true));
            }

            profile.tarot = new[] { collection };
            for (int index = 0; index < changes.Count; index++)
            {
                var change = changes[index];
                changes[index] = (change.Card, change.PreviousRank, FindCard(collection, change.Card.Id)?.rank ?? 0);
            }
        }

        internal static void ApplyWaveClear(TarotCollectionSave collection, TarotDefinition card, long dodges) =>
            ApplyWaveClear(collection, card, new TarotWaveClear(Guid.Empty, dodges, null));

        private static void ApplyWaveClear(TarotCollectionSave collection, TarotDefinition card, TarotWaveClear clear)
        {
            int rank = FindCard(collection, card.Id)?.rank ?? 0;
            if (rank >= card.RankCount)
                return;

            bool unlocking = rank == 0;
            TarotMilestone milestone = unlocking ? card.Unlock : card.GetRank(rank + 1).Milestone;
            ApplyCredit(collection, card, milestone, unlocking, clear.GetCredit(milestone));
        }

        private static void ApplyCredit(TarotCollectionSave collection, TarotDefinition card,
            TarotMilestone milestone, bool unlocking, long credit)
        {
            if (credit <= 0)
                return;

            TarotCardProgress progress = FindCard(collection, card.Id);
            if (progress == null)
            {
                progress = new TarotCardProgress { cardId = card.Id, counters = Array.Empty<TarotMilestoneCounter>() };
                var cards = new List<TarotCardProgress>(collection.cards) { progress };
                collection.cards = cards.ToArray();
            }

            string counterId = CounterId(milestone, unlocking);
            TarotMilestoneCounter counter = FindCounter(progress, counterId);
            if (counter == null)
            {
                counter = new TarotMilestoneCounter { milestoneId = counterId };
                var counters = new List<TarotMilestoneCounter>(progress.counters) { counter };
                progress.counters = counters.ToArray();
            }
            counter.count += Math.Min(credit, long.MaxValue - counter.count);

            if (unlocking && counter.count >= milestone.Count)
                progress.rank = 1;
            if (unlocking)
                return;

            while (progress.rank < card.RankCount)
            {
                TarotMilestone next = card.GetRank(progress.rank + 1).Milestone;
                if (GetCount(progress, next) < next.Count)
                    break;
                progress.rank++;
            }
        }

        internal bool TrySave(TarotCollectionSave collection)
        {
            return IsValid(collection) && file.TryUpdate(profile => profile.tarot = new[] { collection });
        }

        internal static bool IsValid(TarotCollectionSave collection)
        {
            if (collection?.version != TarotCollectionSave.CurrentVersion || collection.cards == null)
                return false;

            if (collection.highestHeroLevel < 0)
                return false;

            var recruits = new HashSet<HeroClass>();
            foreach (HeroClass hero in collection.recruitedHeroes ?? Array.Empty<HeroClass>())
                if (hero == HeroClass.None || !Enum.IsDefined(typeof(HeroClass), hero) || !recruits.Add(hero))
                    return false;

            var cardIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (TarotCardProgress card in collection.cards)
            {
                if (card == null || string.IsNullOrWhiteSpace(card.cardId) || !cardIds.Add(card.cardId) ||
                    card.rank < 0 || card.rank > TarotDefinition.MaxRank || card.counters == null)
                    return false;

                var milestoneIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (TarotMilestoneCounter counter in card.counters)
                {
                    if (counter == null || string.IsNullOrWhiteSpace(counter.milestoneId) ||
                        !milestoneIds.Add(counter.milestoneId) || counter.count < 0)
                        return false;
                }
            }

            return true;
        }
    }
}
