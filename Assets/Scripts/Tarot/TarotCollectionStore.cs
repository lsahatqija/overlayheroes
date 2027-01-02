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

            collection = profile.tarot.Length == 1 ? profile.tarot[0] : new TarotCollectionSave
            {
                version = TarotCollectionSave.CurrentVersion,
                cards = Array.Empty<TarotCardProgress>()
            };
            return true;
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
