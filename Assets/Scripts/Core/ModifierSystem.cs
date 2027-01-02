using OverlayHeroes.Runtime;
using System;
using System.Collections.Generic;

namespace OverlayHeroes.Combat
{
    public enum CombatStat
    {
        HealthRegeneration,
        StaminaRegeneration,
        AttackDamage,
        AttackSpeed,
        AlchemyEfficiency,
        DodgeChance,
        HealingEfficiency,
        PhysicalResistance,
        ArcaneResistance,
        HolyResistance,
        PoisonResistance,
        FreezeResistance,
        CurseResistance,
        BleedResistance,
        ArcanePower,
        HolyPower,
        CriticalChance,
        Discovery,
        CriticalDamage,
        ActionSpeedMultiplier,
        MaximumHealth,
        MaximumStamina,
        Vitality,
        Strength,
        Dexterity,
        Intelligence,
        Faith,
        Endurance,
        Willpower,
        Constitution,
        Luck,
        OutgoingDamageMultiplier,
        IncomingDamageMultiplier
    }

    public enum ModifierOperation { Add, Multiply, Override }
    public enum ModifierStackingPolicy { Stack, Replace, Refresh }

    [Flags]
    public enum ModifierDirection { None = 0, Buff = 1, Debuff = 2 }

    public struct ModifierTotals
    {
        public float BuffAdd { get; internal set; }
        public float DebuffAdd { get; internal set; }
        public float BuffMultiplier { get; internal set; }
        public float DebuffMultiplier { get; internal set; }

        public static ModifierTotals Neutral => new ModifierTotals
        {
            BuffMultiplier = 1f,
            DebuffMultiplier = 1f
        };

        internal void Add(float amount)
        {
            if (amount > 0f)
                BuffAdd += amount;
            else
                DebuffAdd += amount;
        }
    }

    public readonly struct CombatModifier
    {
        public CombatModifier(string sourceId, CombatStat stat, ModifierOperation operation, float value,
            string stackingGroup, ModifierStackingPolicy stackingPolicy)
        {
            SourceId = sourceId ?? string.Empty;
            Stat = stat;
            Operation = operation;
            Value = value;
            StackingGroup = stackingGroup ?? string.Empty;
            StackingPolicy = stackingPolicy;
        }

        public string SourceId { get; }
        public CombatStat Stat { get; }
        public ModifierOperation Operation { get; }
        public float Value { get; }
        public string StackingGroup { get; }
        public ModifierStackingPolicy StackingPolicy { get; }
    }

    public sealed class ModifierSet
    {
        private readonly List<Entry> entries = new List<Entry>();
        public uint Version { get; private set; }
        public event Action<CombatStat> Changed;

        public IDisposable Apply(CombatModifier modifier) => Apply(modifier, null, null);

        internal IDisposable Apply(CombatModifier modifier, DamageType? damageType, Func<bool> condition)
        {
            if (modifier.StackingPolicy != ModifierStackingPolicy.Stack)
                RemoveGroup(modifier.Stat, modifier.StackingGroup);

            var entry = new Entry(Guid.NewGuid(), modifier, damageType, condition);
            entries.Add(entry);
            Version++;
            Changed?.Invoke(modifier.Stat);
            return new Handle(this, entry.Id, modifier.Stat);
        }

        public ModifierDirection GetDirections(CombatStat stat, float baseValue)
        {
            ModifierDirection directions = ModifierDirection.None;
            foreach (Entry entry in entries)
            {
                CombatModifier modifier = entry.Modifier;
                if (!entry.Matches(stat, null))
                    continue;

                float neutral = modifier.Operation switch
                {
                    ModifierOperation.Multiply => 1f,
                    ModifierOperation.Override => baseValue,
                    _ => 0f
                };
                if (modifier.Value > neutral)
                    directions |= ModifierDirection.Buff;
                else if (modifier.Value < neutral)
                    directions |= ModifierDirection.Debuff;
            }
            return directions;
        }

        public float Evaluate(CombatStat stat, float baseValue, DamageType? damageType = null)
        {
            float value = baseValue;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Modifier.Operation == ModifierOperation.Add && entries[i].Matches(stat, damageType))
                    value += entries[i].Modifier.Value;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Modifier.Operation == ModifierOperation.Multiply && entries[i].Matches(stat, damageType))
                    value *= entries[i].Modifier.Value;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Modifier.Operation == ModifierOperation.Override && entries[i].Matches(stat, damageType))
                    value = entries[i].Modifier.Value;
            return value;
        }

        public ModifierTotals GetTotals(CombatStat stat, float baseline)
        {
            ModifierTotals totals = ModifierTotals.Neutral;
            AccumulateTotals(stat, baseline, ref totals);
            return totals;
        }

        internal void AccumulateTotals(CombatStat stat, float baseline, ref ModifierTotals totals)
        {
            float? replacement = null;
            foreach (Entry entry in entries)
            {
                CombatModifier modifier = entry.Modifier;
                if (!entry.Matches(stat, null))
                    continue;

                switch (modifier.Operation)
                {
                    case ModifierOperation.Add:
                        totals.Add(modifier.Value);
                        break;
                    case ModifierOperation.Multiply when modifier.Value > 1f:
                        totals.BuffMultiplier *= modifier.Value;
                        break;
                    case ModifierOperation.Multiply when modifier.Value < 1f:
                        totals.DebuffMultiplier *= modifier.Value;
                        break;
                    case ModifierOperation.Override:
                        replacement = modifier.Value;
                        break;
                }
            }

            if (replacement.HasValue)
                totals.Add(replacement.Value - baseline);
        }

        private void RemoveGroup(CombatStat stat, string group) =>
            entries.RemoveAll(entry => entry.Modifier.Stat == stat && entry.Modifier.StackingGroup == group);

        private void Remove(Guid id, CombatStat stat)
        {
            if (entries.RemoveAll(entry => entry.Id == id) > 0)
            {
                Version++;
                Changed?.Invoke(stat);
            }
        }

        private readonly struct Entry
        {
            private readonly DamageType? damageType;
            private readonly Func<bool> condition;

            public Entry(Guid id, CombatModifier modifier, DamageType? damageType, Func<bool> condition)
            {
                Id = id;
                Modifier = modifier;
                this.damageType = damageType;
                this.condition = condition;
            }

            public Guid Id { get; }
            public CombatModifier Modifier { get; }

            public bool Matches(CombatStat stat, DamageType? type) => Modifier.Stat == stat &&
                (!damageType.HasValue || damageType == type) && (condition == null || condition());
        }

        private sealed class Handle : IDisposable
        {
            private ModifierSet owner;
            private readonly Guid id;
            private readonly CombatStat stat;

            public Handle(ModifierSet owner, Guid id, CombatStat stat)
            {
                this.owner = owner;
                this.id = id;
                this.stat = stat;
            }

            public void Dispose()
            {
                if (owner == null) return;
                owner.Remove(id, stat);
                owner = null;
            }
        }
    }
}
