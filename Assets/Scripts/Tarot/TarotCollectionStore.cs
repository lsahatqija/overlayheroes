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
        internal long Dodges { get; }
        private readonly IReadOnlyDictionary<EnemyTags, long> taggedKills;

        internal TarotWaveClear(Guid id, long dodges, IReadOnlyDictionary<EnemyTags, long> taggedKills)
        {
            Id = id;
            Dodges = dodges;
            this.taggedKills = taggedKills;
        }

        internal long GetTaggedKills(EnemyTags tag) =>
            taggedKills != null && taggedKills.TryGetValue(tag, out long count) ? count : 0;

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

        private static string CounterId(TarotMilestone milestone, bool unlocking) => milestone.EnemyTag.HasValue
            ? $"{milestone.Metric}.{milestone.EnemyTag.Value}{(unlocking ? ".Unlock" : "")}"
            : milestone.Metric.ToString();

        private static TarotMilestoneCounter FindCounter(TarotCardProgress progress, string id) =>
            progress == null ? null : Array.Find(progress.counters, counter => counter.milestoneId == id);

        internal static void SettleWaveClears(PlayerSave profile, CampaignRunSave campaign,
            IReadOnlyList<TarotDefinition> cards, List<TarotWaveClear> clears,
            List<(TarotDefinition Card, int PreviousRank, int Rank)> changes)
        {
            TarotCollectionSave collection = GetCollection(profile);
            foreach (TarotDefinition card in cards)
                changes.Add((card, FindCard(collection, card.Id)?.rank ?? 0, 0));
            // The checkpoint and its award cursor are written in the same file replacement.
            // If the same batch is retried, resume after its last committed encounter.
            int lastSettled = clears.FindIndex(clear => clear.Id.ToString("N") == campaign.lastTarotEncounter);
            for (int index = lastSettled + 1; index < clears.Count; index++)
            {
                var clear = clears[index];
                foreach (TarotDefinition card in cards)
                    ApplyWaveClear(collection, card, clear);
                campaign.lastTarotEncounter = clear.Id.ToString("N");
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
            TarotCardProgress progress = FindCard(collection, card.Id);
            if (progress == null)
            {
                progress = new TarotCardProgress { cardId = card.Id, counters = Array.Empty<TarotMilestoneCounter>() };
                var cards = new List<TarotCardProgress>(collection.cards) { progress };
                collection.cards = cards.ToArray();
            }

            if (progress.rank >= card.RankCount)
                return;

            bool unlocking = progress.rank == 0;
            TarotMilestone milestone = unlocking ? card.Unlock : card.GetRank(progress.rank + 1).Milestone;
            long credit = milestone.Metric switch
            {
                TarotMilestoneMetric.WaveClears => 1,
                TarotMilestoneMetric.Dodges => clear.Dodges,
                TarotMilestoneMetric.TaggedEnemyKills => clear.GetTaggedKills(milestone.EnemyTag.Value),
                _ => 0
            };
            if (credit == 0)
                return;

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
