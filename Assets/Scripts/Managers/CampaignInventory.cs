using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OverlayHeroes.Core;
using OverlayHeroes.Loadouts;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    public enum InventoryCommandResult { Rejected, Applied, Deferred }

    [Serializable]
    public sealed class OwnedItem
    {
        public RolledItem item;
        public bool favorite;
        public HeroClass hero;
        public int slot;
    }

    [Serializable]
    internal sealed class InventorySave
    {
        public OwnedItem[] items;
        public string[] soldIds;
    }

    public sealed class InventorySnapshot
    {
        public long Revision { get; }
        public IReadOnlyList<OwnedItem> Items { get; }
        public IReadOnlyList<string> PendingItemIds { get; }

        internal InventorySnapshot(long revision, OwnedItem[] items, string[] pendingItemIds)
        {
            Revision = revision;
            Items = Array.AsReadOnly(items);
            PendingItemIds = Array.AsReadOnly(pendingItemIds);
        }
    }

    // Campaign commands and effect lifetime notifications run on Unity's main thread.
    public sealed class CampaignInventory
    {
        public const int SlotsPerHero = 2;
        public const int Capacity = 96;

        const string AutoSellKey = "Inventory.AutoSell";
        internal static bool AutoSell
        {
            get => PlayerPrefs.GetInt(AutoSellKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(AutoSellKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        readonly Dictionary<string, OwnedItem> items = new Dictionary<string, OwnedItem>(StringComparer.Ordinal);
        readonly List<OwnedItem> acquisitionOrder = new List<OwnedItem>();
        readonly HashSet<string> soldIds = new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<string, PendingChange> pending = new Dictionary<string, PendingChange>(StringComparer.Ordinal);
        readonly HashSet<EffectLease> activeEffects = new HashSet<EffectLease>();
        readonly Dictionary<(string itemId, string effectId), ActiveEffectState> effectStates =
            new Dictionary<(string itemId, string effectId), ActiveEffectState>();
        readonly Func<HeroClass, bool> isHeroPresent;
        readonly Func<bool> isCampaignRunning;
        readonly Action<BigInteger> creditEssence;
        readonly Func<InventorySave, BigInteger, bool> saveChange;
        readonly Signal<long> changed = new Signal<long>();
        long revision;
        internal long Revision => revision;
        internal int Count => items.Count;

        internal CampaignInventory(Func<HeroClass, bool> isHeroPresent, Action<BigInteger> creditEssence,
            Func<bool> isCampaignRunning, Func<InventorySave, BigInteger, bool> saveChange = null)
        {
            this.isHeroPresent = isHeroPresent;
            this.creditEssence = creditEssence;
            this.isCampaignRunning = isCampaignRunning;
            this.saveChange = saveChange;
        }

        public InventorySnapshot Snapshot() => new InventorySnapshot(revision, acquisitionOrder.Select(Copy).ToArray(),
            items.Keys.Where(IsReserved).ToArray());

        internal RolledItem GetEquippedItem(HeroClass hero, int slot) =>
            items.Values.FirstOrDefault(item => item.hero == hero && item.slot == slot)?.item;

        internal bool IsSlotAvailable(HeroClass hero, int slot) => GetEquippedItem(hero, slot) == null &&
            !pending.Values.Any(change => change.Hero == hero && change.Slot == slot);

        internal ActiveEffectState GetEffectState(string itemId, EffectDefinition effect)
        {
            var key = (itemId, effect.Id);
            if (!effectStates.TryGetValue(key, out ActiveEffectState state))
            {
                state = new ActiveEffectState(effect);
                effectStates.Add(key, state);
            }
            return state;
        }

        internal void RosterChanged() => PublishChange();

        public IDisposable Subscribe(Action<long> listener) => changed.Subscribe(listener);

        public bool Grant(RolledItem item)
        {
            if (!isCampaignRunning() || Count >= Capacity || !CanAdd(item) ||
                !SaveChange(added: new[] { item }))
                return false;
            AddItem(item);
            PublishChange();
            return true;
        }

        internal RolledItem[] PlanRewardClaim(IEnumerable<RolledItem> rewards, out OwnedItem[] autoSales)
        {
            RolledItem[] incoming = rewards.Where(CanAdd).GroupBy(item => item.instanceId)
                .Select(group => group.First()).ToArray();
            int claimCount = PreviewRewardClaim(incoming.Length, out int saleCount);
            autoSales = saleCount > 0
                ? acquisitionOrder.Where(CanBulkSell).OrderBy(item => item.item.essenceSaleValue).Take(saleCount).ToArray()
                : Array.Empty<OwnedItem>();
            return incoming.Take(claimCount).ToArray();
        }

        internal int PreviewRewardClaim(int rewardCount, out int saleCount)
        {
            int available = Capacity - Count;
            int desired = Math.Min(Capacity, rewardCount);
            int overflow = desired - available;
            saleCount = rewardCount > 0 && overflow > 0 && AutoSell
                ? acquisitionOrder.Where(CanBulkSell).Take(overflow).Count()
                : 0;
            int claimCount = Math.Min(desired, Math.Max(0, available + saleCount));
            if (claimCount == 0)
                saleCount = 0;
            return claimCount;
        }

        internal void GrantRewards(IEnumerable<RolledItem> rewards, OwnedItem[] autoSales)
        {
            if (!isCampaignRunning())
                return;

            bool changed = false;
            BigInteger credit = BigInteger.Zero;
            foreach (OwnedItem item in autoSales)
            {
                credit += RemoveSold(item);
                changed = true;
            }
            foreach (RolledItem reward in rewards)
                changed |= AddItem(reward);
            if (changed)
                PublishChange(credit);
        }

        internal bool CanAdd(RolledItem item) => IsValid(item) &&
            !items.ContainsKey(item.instanceId) && !soldIds.Contains(item.instanceId);

        bool AddItem(RolledItem item)
        {
            if (Count >= Capacity || !CanAdd(item))
                return false;

            AddOwnedItem(Copy(new OwnedItem { item = item }));
            return true;
        }

        void AddOwnedItem(OwnedItem item)
        {
            items.Add(item.item.instanceId, item);
            acquisitionOrder.Add(item);
        }

        public InventoryCommandResult Equip(long expectedRevision, string id, HeroClass hero, int slot,
            string confirmedDisplacedId = null)
        {
            if (!TryGetAvailable(expectedRevision, id, out OwnedItem source) ||
                hero == HeroClass.None || !isHeroPresent(hero) || slot < 0 || slot >= SlotsPerHero ||
                (source.hero == hero && source.slot == slot) ||
                pending.Values.Any(change => change.Hero == hero && change.Slot == slot))
                return InventoryCommandResult.Rejected;

            OwnedItem displaced = items.Values.FirstOrDefault(item => item.hero == hero && item.slot == slot);
            if (displaced?.item.instanceId != confirmedDisplacedId ||
                (displaced != null && IsReserved(displaced.item.instanceId)))
                return InventoryCommandResult.Rejected;

            return ApplyOrDefer(new PendingChange(source, displaced, hero, slot, sell: false));
        }

        public InventoryCommandResult Unequip(long expectedRevision, string id)
        {
            if (!TryGetAvailable(expectedRevision, id, out OwnedItem item) || item.hero == HeroClass.None)
                return InventoryCommandResult.Rejected;

            return ApplyOrDefer(new PendingChange(item, null, HeroClass.None, 0, sell: false));
        }

        public InventoryCommandResult Sell(long expectedRevision, string id)
        {
            if (!TryGetAvailable(expectedRevision, id, out OwnedItem item))
                return InventoryCommandResult.Rejected;

            return ApplyOrDefer(new PendingChange(item, null, HeroClass.None, 0, sell: true));
        }

        public int SellAll(long expectedRevision)
        {
            if (!MatchesRevision(expectedRevision))
                return 0;

            OwnedItem[] eligible = items.Values.Where(CanBulkSell).ToArray();
            if (eligible.Length == 0)
                return 0;

            BigInteger total = SaleValue(eligible);
            if (!SaveChange(removed: eligible, credit: total))
                return 0;

            foreach (OwnedItem item in eligible)
                RemoveSold(item);

            PublishChange(total);
            return eligible.Length;
        }

        bool CanBulkSell(OwnedItem item) =>
            item.hero == HeroClass.None && !item.favorite && !IsReserved(item.item.instanceId);

        public bool SetFavorite(long expectedRevision, string id, bool favorite)
        {
            if (!MatchesRevision(expectedRevision) || id == null || !items.TryGetValue(id, out OwnedItem item) ||
                item.favorite == favorite)
                return false;

            if (!SaveChange(update: save => FindSavedItem(save, item).favorite = favorite))
                return false;
            item.favorite = favorite;
            PublishChange();
            return true;
        }

        // Dispose when an effect completes or is canceled. Each active effect owns one lease.
        public IDisposable BeginEffect(string id, HeroClass wearer)
        {
            if (!isCampaignRunning() || id == null || wearer == HeroClass.None || !isHeroPresent(wearer) ||
                !items.TryGetValue(id, out OwnedItem item) || item.hero != wearer || IsReserved(id))
                return null;

            var lease = new EffectLease(this, item);
            activeEffects.Add(lease);
            return lease;
        }

        internal void HeroDied(HeroClass hero)
        {
            if (hero == HeroClass.None)
                return;

            string[] canceled = pending.Where(entry => entry.Value.Involves(hero))
                .Select(entry => entry.Key).ToArray();
            foreach (string id in canceled)
                pending.Remove(id);

            activeEffects.RemoveWhere(lease => lease.Item.hero == hero);
            PublishChange();
        }

        internal InventorySave Capture(RolledItem[] incomingRewards = null, OwnedItem[] autoSales = null)
        {
            IEnumerable<OwnedItem> owned = acquisitionOrder;
            IEnumerable<string> sold = soldIds;
            if (autoSales != null)
            {
                var saleIds = new HashSet<string>(autoSales.Select(item => item.item.instanceId));
                owned = owned.Where(item => !saleIds.Contains(item.item.instanceId));
                sold = sold.Concat(saleIds);
            }
            if (incomingRewards != null)
                owned = owned.Concat(incomingRewards.Select(item => new OwnedItem { item = item }));
            return new InventorySave
            {
                items = owned.Select(Copy).ToArray(),
                soldIds = sold.ToArray()
            };
        }

        internal void Restore(InventorySave save)
        {
            items.Clear();
            acquisitionOrder.Clear();
            soldIds.Clear();
            pending.Clear();
            activeEffects.Clear();
            effectStates.Clear();

            if (save?.soldIds != null)
                soldIds.UnionWith(save.soldIds.Where(id => !string.IsNullOrWhiteSpace(id)));
            if (save?.items != null)
            {
                foreach (OwnedItem item in save.items)
                {
                    if (!IsValid(item?.item) || soldIds.Contains(item.item.instanceId) ||
                        items.ContainsKey(item.item.instanceId))
                        continue;

                    OwnedItem copy = Copy(item);
                    if (copy.hero == HeroClass.None || copy.slot < 0 || copy.slot >= SlotsPerHero ||
                        items.Values.Any(other => other.hero == copy.hero && other.slot == copy.slot))
                        Move(copy, HeroClass.None, 0);
                    AddOwnedItem(copy);
                }
            }

            PublishChange();
        }

        bool MatchesRevision(long expectedRevision) => isCampaignRunning() && expectedRevision == revision;

        bool TryGetAvailable(long expectedRevision, string id, out OwnedItem item)
        {
            item = null;
            return MatchesRevision(expectedRevision) && id != null &&
                items.TryGetValue(id, out item) && !IsReserved(id);
        }

        bool IsReserved(string id) =>
            pending.ContainsKey(id) || pending.Values.Any(change => change.Displaced?.item.instanceId == id);

        bool IsBlocked(PendingChange change) => activeEffects.Any(lease =>
            lease.Item == change.Source || lease.Item == change.Displaced);

        InventoryCommandResult ApplyOrDefer(PendingChange change)
        {
            if (IsBlocked(change))
            {
                pending.Add(change.Source.item.instanceId, change);
                PublishChange();
                return InventoryCommandResult.Deferred;
            }

            return Commit(change) ? InventoryCommandResult.Applied : InventoryCommandResult.Rejected;
        }

        void CompleteEffect(EffectLease lease)
        {
            if (!activeEffects.Remove(lease) || !isCampaignRunning())
                return;

            var ready = pending.FirstOrDefault(entry =>
                (entry.Value.Source == lease.Item || entry.Value.Displaced == lease.Item) && !IsBlocked(entry.Value));
            if (ready.Key == null)
                return;

            pending.Remove(ready.Key);
            if (!Commit(ready.Value))
                PublishChange();
        }

        bool Commit(PendingChange change)
        {
            if (change.Sell)
            {
                BigInteger credit = change.Source.item.essenceSaleValue;
                if (!SaveChange(removed: new[] { change.Source }, credit: credit))
                    return false;
                PublishChange(RemoveSold(change.Source));
                return true;
            }

            if (!SaveChange(update: save =>
            {
                if (change.Displaced != null)
                    Move(FindSavedItem(save, change.Displaced), HeroClass.None, 0);
                Move(FindSavedItem(save, change.Source), change.Hero, change.Slot);
            }))
                return false;
            if (change.Displaced != null)
                Move(change.Displaced, HeroClass.None, 0);
            Move(change.Source, change.Hero, change.Slot);
            PublishChange();
            return true;
        }

        bool SaveChange(RolledItem[] added = null, OwnedItem[] removed = null,
            BigInteger credit = default, Action<InventorySave> update = null)
        {
            if (saveChange == null)
                return true;
            InventorySave save = Capture(added, removed);
            update?.Invoke(save);
            return saveChange(save, credit);
        }

        static OwnedItem FindSavedItem(InventorySave save, OwnedItem item) =>
            Array.Find(save.items, entry => entry.item.instanceId == item.item.instanceId);

        static BigInteger SaleValue(IEnumerable<OwnedItem> owned) =>
            owned.Aggregate(BigInteger.Zero, (total, item) => total + item.item.essenceSaleValue);

        BigInteger RemoveSold(OwnedItem item)
        {
            items.Remove(item.item.instanceId);
            acquisitionOrder.Remove(item);
            soldIds.Add(item.item.instanceId);
            foreach (var key in effectStates.Keys.Where(key => key.itemId == item.item.instanceId).ToArray())
                effectStates.Remove(key);
            return item.item.essenceSaleValue;
        }

        void PublishChange(BigInteger credit = default)
        {
            ++revision;
            try
            {
                if (credit > 0)
                    creditEssence(credit);
            }
            finally
            {
                changed.PublishSafely(revision, Debug.LogException);
            }
        }

        static bool IsValid(RolledItem item) =>
            item != null && !string.IsNullOrWhiteSpace(item.instanceId) && item.essenceSaleValue >= 0;

        static OwnedItem Copy(OwnedItem item) => JsonUtility.FromJson<OwnedItem>(JsonUtility.ToJson(item));

        static void Move(OwnedItem item, HeroClass hero, int slot)
        {
            item.hero = hero;
            item.slot = slot;
        }

        sealed class PendingChange
        {
            internal readonly OwnedItem Source;
            internal readonly OwnedItem Displaced;
            internal readonly HeroClass Hero;
            internal readonly int Slot;
            internal readonly bool Sell;

            internal PendingChange(OwnedItem source, OwnedItem displaced, HeroClass hero, int slot, bool sell)
            {
                Source = source;
                Displaced = displaced;
                Hero = hero;
                Slot = slot;
                Sell = sell;
            }

            internal bool Involves(HeroClass hero) =>
                Source.hero == hero || Hero == hero || Displaced?.hero == hero;
        }

        sealed class EffectLease : IDisposable
        {
            readonly CampaignInventory inventory;
            internal readonly OwnedItem Item;

            internal EffectLease(CampaignInventory inventory, OwnedItem item)
            {
                this.inventory = inventory;
                Item = item;
            }

            public void Dispose() => inventory.CompleteEffect(this);
        }
    }
}
