using System;
using System.Collections.Generic;
using System.Linq;
using OverlayHeroes.Combat;
using OverlayHeroes.Loadouts;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    internal sealed class HeroEquipment : IDisposable
    {
        readonly Hero wearer;
        readonly CampaignInventory inventory;
        readonly HeroClass hero;
        readonly EquippedItem[] slots = new EquippedItem[CampaignInventory.SlotsPerHero];
        readonly IDisposable subscription;
        bool disposed;
        bool refreshing;
        bool refreshRequested;
        double time;

        internal HeroEquipment(Hero wearer, CampaignInventory inventory, HeroClass hero)
        {
            this.wearer = wearer;
            this.inventory = inventory;
            this.hero = hero;
            subscription = inventory.Subscribe(_ => Refresh());
            Refresh();
        }

        void Refresh()
        {
            refreshRequested = true;
            if (refreshing)
                return;

            refreshing = true;
            try
            {
                while (refreshRequested && !disposed && wearer.IsAlive)
                {
                    refreshRequested = false;
                    for (int slot = 0; slot < slots.Length; slot++)
                    {
                        if (slots[slot] is EquippedItem previous &&
                            previous.Item != inventory.GetEquippedItem(hero, slot))
                        {
                            slots[slot] = null;
                            previous.Dispose();
                        }
                    }
                    for (int slot = 0; slot < slots.Length && !disposed && wearer.IsAlive; slot++)
                    {
                        RolledItem item = inventory.GetEquippedItem(hero, slot);
                        if (slots[slot] == null && item != null)
                        {
                            var equipped = new EquippedItem(item);
                            slots[slot] = equipped;
                            equipped.Install(wearer.CombatantState.Modifiers, inventory);
                        }
                    }
                }
            }
            finally
            {
                refreshing = false;
            }
        }

        internal IDisposable TryActivate(string itemId, string effectId, float durationSeconds)
        {
            if (disposed || !(durationSeconds > 0f) || float.IsInfinity(durationSeconds))
                return null;
            EquippedItem item = Array.Find(slots, slot => slot != null && slot.Item.instanceId == itemId);
            if (item == null || !item.ActiveEffects.TryGetValue(effectId ?? string.Empty, out TimedEffect effect))
                return null;

            IDisposable lease = inventory.BeginEffect(itemId, hero);
            if (lease == null)
                return null;
            return effect.TryStart(time, durationSeconds, wearer.CombatantState.Modifiers, lease);
        }

        internal void Advance(float seconds)
        {
            time += seconds;
            foreach (EquippedItem item in slots)
                if (item != null)
                    foreach (TimedEffect effect in item.ActiveEffects.Values)
                        effect.Advance(time);
        }

        internal void CancelPendingChanges() => inventory.HeroDied(hero);

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            subscription.Dispose();
            foreach (EquippedItem item in slots)
                item?.Dispose();
            Array.Clear(slots, 0, slots.Length);
        }

        sealed class EquippedItem : IDisposable
        {
            internal RolledItem Item { get; }
            internal Dictionary<string, TimedEffect> ActiveEffects { get; } =
                new Dictionary<string, TimedEffect>(StringComparer.Ordinal);
            readonly List<IDisposable> passives = new List<IDisposable>();

            internal EquippedItem(RolledItem item) => Item = item;

            internal void Install(ModifierSet target, CampaignInventory inventory)
            {
                if (Item.effects == null)
                    return;
                foreach (RolledItemEffect effect in Item.effects)
                {
                    if (effect == null || effect.modifiers == null)
                        continue;
                    var modifiers = effect.modifiers.Where(modifier => modifier != null &&
                        Enum.IsDefined(typeof(CombatStat), modifier.stat) &&
                        Enum.IsDefined(typeof(ModifierOperation), modifier.operation) &&
                        Enum.IsDefined(typeof(ModifierStackingPolicy), modifier.stackingPolicy) &&
                        !float.IsNaN(modifier.value) && !float.IsInfinity(modifier.value))
                        .Select(modifier => modifier.CreateModifier(Item.instanceId)).ToArray();
                    if (modifiers.Length == 0)
                        continue;
                    if (effect.activation == EffectActivation.Passive)
                    {
                        foreach (CombatModifier modifier in modifiers)
                            passives.Add(target.Apply(modifier));
                    }
                    else if (effect.activation is EffectActivation.Active or EffectActivation.Triggered &&
                        !string.IsNullOrWhiteSpace(effect.effectId) && !ActiveEffects.ContainsKey(effect.effectId) &&
                        effect.cooldownSeconds >= 0 && !float.IsInfinity(effect.cooldownSeconds) && effect.charges >= 0)
                    {
                        var definition = new EffectDefinition(effect.effectId,
                            string.IsNullOrWhiteSpace(effect.nameKey) ? effect.effectId : effect.nameKey,
                            effect.activation, modifiers, effect.cooldownSeconds, effect.charges);
                        ActiveEffects.Add(effect.effectId,
                            new TimedEffect(inventory.GetEffectState(Item.instanceId, definition)));
                    }
                }
            }

            public void Dispose()
            {
                foreach (IDisposable passive in passives)
                    passive.Dispose();
                foreach (TimedEffect effect in ActiveEffects.Values)
                    effect.End();
            }
        }

        sealed class TimedEffect
        {
            readonly ActiveEffectState state;
            Activation active;

            internal TimedEffect(ActiveEffectState state) => this.state = state;

            internal IDisposable TryStart(double now, float duration, ModifierSet target, IDisposable lease)
            {
                if (active != null || !state.TryActivate(Time.timeAsDouble, target))
                {
                    lease.Dispose();
                    return null;
                }
                active = new Activation(this, lease, now + duration);
                return active;
            }

            internal void Advance(double now)
            {
                if (active != null && now >= active.EndTime)
                    active.Dispose();
            }

            internal void End() => active?.Dispose();

            sealed class Activation : IDisposable
            {
                readonly TimedEffect effect;
                readonly IDisposable lease;
                internal double EndTime { get; }

                internal Activation(TimedEffect effect, IDisposable lease, double endTime)
                {
                    this.effect = effect;
                    this.lease = lease;
                    EndTime = endTime;
                }

                public void Dispose()
                {
                    if (effect.active != this)
                        return;
                    effect.active = null;
                    try { effect.state.Clear(); }
                    finally { lease.Dispose(); }
                }
            }
        }
    }
}
