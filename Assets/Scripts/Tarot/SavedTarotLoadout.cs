using System;
using System.Collections.Generic;
using OverlayHeroes.Loadouts;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    internal sealed class SavedTarotLoadout
    {
        internal const int SlotCount = 4;

        private readonly PlayerSaveFile file;
        private readonly TarotCard[] cards = new TarotCard[SlotCount];
        internal PartyTarotLoadout Effects { get; } = new PartyTarotLoadout(SlotCount);
        internal event Action Changed;

        internal SavedTarotLoadout(PlayerSaveFile file)
        {
            this.file = file;
        }

        internal TarotCard GetCard(int slot) => cards[slot];

        internal bool IsEquipped(TarotCard card) => card != null &&
            Array.Exists(cards, equipped => equipped != null && equipped.cardId == card.cardId);

        internal void Restore(IEnumerable<TarotCard> catalog)
        {
            if (!file.TryRead(out PlayerSave profile))
                return;

            var byId = new Dictionary<string, TarotCard>(StringComparer.Ordinal);
            foreach (TarotCard card in catalog)
                if (card != null && !string.IsNullOrWhiteSpace(card.cardId))
                    byId.TryAdd(card.cardId, card);

            var equippedIds = new HashSet<string>(StringComparer.Ordinal);
            string[] saved = profile.tarotLoadout ?? Array.Empty<string>();
            for (int slot = 0; slot < SlotCount; slot++)
            {
                string id = slot < saved.Length ? saved[slot] : null;
                if (string.IsNullOrWhiteSpace(id) || !byId.TryGetValue(id, out TarotCard card) || !equippedIds.Add(id))
                {
                    Effects.Unequip(slot);
                    cards[slot] = null;
                    continue;
                }

                TarotDefinition definition = GetEquippedDefinition(card, TarotCollectionStore.GetCollection(profile));
                if (definition != null)
                    Effects.Equip(slot, definition);
                else
                    Effects.Unequip(slot);
                cards[slot] = definition != null ? card : null;
            }
            Changed?.Invoke();
        }

        internal bool TryEquip(TarotCard card, int? targetSlot = null)
        {
            if (card == null || string.IsNullOrWhiteSpace(card.cardId) || IsEquipped(card))
                return false;

            int slot = targetSlot ?? Array.FindIndex(cards, equipped => equipped == null);
            if (slot < 0 || slot >= SlotCount || cards[slot] != null)
                return false;

            if (!file.TryRead(out PlayerSave profile))
                return false;

            TarotDefinition definition = GetEquippedDefinition(card, TarotCollectionStore.GetCollection(profile));
            if (definition == null || !TrySaveSlot(slot, card))
                return false;

            Effects.Equip(slot, definition);
            cards[slot] = card;
            Changed?.Invoke();
            return true;
        }

        internal bool TryUnequip(int slot)
        {
            if (slot < 0 || slot >= SlotCount || cards[slot] == null || !TrySaveSlot(slot, null))
                return false;

            Effects.Unequip(slot);
            cards[slot] = null;
            Changed?.Invoke();
            return true;
        }

        private bool TrySaveSlot(int slot, TarotCard card)
        {
            var ids = new string[SlotCount];
            for (int index = 0; index < SlotCount; index++)
                ids[index] = (index == slot ? card : cards[index])?.cardId ?? string.Empty;

            return file.TryUpdate(profile => profile.tarotLoadout = ids);
        }

        internal void RefreshProgress(IReadOnlyList<(TarotDefinition Card, int PreviousRank, int Rank)> changes)
        {
            foreach (var change in changes)
            {
                if (change.Rank == change.PreviousRank || change.Rank <= 0)
                    continue;

                int slot = Array.FindIndex(cards, card => card != null && card.cardId == change.Card.Id);
                if (slot >= 0)
                    Effects.Equip(slot, change.Card.AtRank(change.Rank));
            }
            Changed?.Invoke();
        }

        private static TarotDefinition GetEquippedDefinition(TarotCard card, TarotCollectionSave collection)
        {
            TarotDefinition definition = CreateDefinition(card);
            if (definition?.Unlock == null)
                return definition;

            int rank = TarotCollectionStore.FindCard(collection, definition.Id)?.rank ?? 0;
            return rank > 0 && rank <= definition.RankCount
                ? definition.AtRank(rank)
                : null;
        }

        private static TarotDefinition CreateDefinition(TarotCard card)
        {
            try
            {
                return card.CreateDefinition();
            }
            catch (Exception exception) when (exception is ArgumentException || exception is InvalidOperationException)
            {
                Debug.LogWarning($"Tarot card '{card.cardId}' could not be equipped. {exception.Message}");
                return null;
            }
        }
    }
}
