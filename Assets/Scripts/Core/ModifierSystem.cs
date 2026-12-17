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
        ActionSpeedMultiplier
    }

    public enum ModifierOperation { Add, Multiply, Override }
    public enum ModifierStackingPolicy { Stack, Replace, Refresh }

    [Flags]
    public enum ModifierDirection { None = 0, Buff = 1, Debuff = 2 }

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

        public IDisposable Apply(CombatModifier modifier)
        {
            if (modifier.StackingPolicy != ModifierStackingPolicy.Stack)
                RemoveGroup(modifier.Stat, modifier.StackingGroup);

            var entry = new Entry(Guid.NewGuid(), modifier);
            entries.Add(entry);
            Version++;
            return new Handle(this, entry.Id);
        }

        public ModifierDirection GetDirections(CombatStat stat, float baseValue)
        {
            ModifierDirection directions = ModifierDirection.None;
            foreach (Entry entry in entries)
            {
                CombatModifier modifier = entry.Modifier;
                if (modifier.Stat != stat)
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

        public float Evaluate(CombatStat stat, float baseValue)
        {
            float value = baseValue;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Modifier.Stat == stat && entries[i].Modifier.Operation == ModifierOperation.Add)
                    value += entries[i].Modifier.Value;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Modifier.Stat == stat && entries[i].Modifier.Operation == ModifierOperation.Multiply)
                    value *= entries[i].Modifier.Value;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Modifier.Stat == stat && entries[i].Modifier.Operation == ModifierOperation.Override)
                    value = entries[i].Modifier.Value;
            return value;
        }

        private void RemoveGroup(CombatStat stat, string group) =>
            entries.RemoveAll(entry => entry.Modifier.Stat == stat && entry.Modifier.StackingGroup == group);

        private void Remove(Guid id)
        {
            if (entries.RemoveAll(entry => entry.Id == id) > 0)
                Version++;
        }

        private readonly struct Entry
        {
            public Entry(Guid id, CombatModifier modifier) { Id = id; Modifier = modifier; }
            public Guid Id { get; }
            public CombatModifier Modifier { get; }
        }

        private sealed class Handle : IDisposable
        {
            private ModifierSet owner;
            private readonly Guid id;
            public Handle(ModifierSet owner, Guid id) { this.owner = owner; this.id = id; }
            public void Dispose()
            {
                if (owner == null) return;
                owner.Remove(id);
                owner = null;
            }
        }
    }
}
