using System;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{
    [Serializable]
    public enum EnemyTags
    {
        Undead,
        Ghost,
        Beast,
        Humanoid,
        Knight,
        Plant,
        Construct,
        Dragon,
        Demon,
        Angel,
        Horror,
        Psychic
    }

    public enum DamageType
    {
        Physical,
        Arcane,
        Holy,
        Poison,
        Freeze,
        Curse,
        Bleed
    }
}

namespace OverlayHeroes.Combat
{
    using OverlayHeroes.Runtime;

    public interface ICombatClock
    {
        double Now { get; }
    }

    public interface IRandomSource
    {
        float NextUnit();
    }

    public interface ICombatTraceSink
    {
        void Record(CombatTraceEntry entry);
    }

    public sealed class ManualCombatClock : ICombatClock
    {
        public double Now { get; private set; }

        public void Advance(double seconds)
        {
            if (seconds < 0d)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            Now += seconds;
        }
    }

    public sealed class SeededRandomSource : IRandomSource
    {
        private readonly Random random;

        public SeededRandomSource(int seed) => random = new Random(seed);

        public float NextUnit() => (float)random.NextDouble();
    }

    public enum CombatFaction { Heroes, Enemies }

    public enum CombatTraceKind { Damage, Miss, Heal, Stamina, Regeneration, Death }

    public readonly struct CombatTraceEntry
    {
        public CombatTraceEntry(double time, CombatTraceKind kind, string sourceId, string targetId, float amount)
        {
            Time = time;
            Kind = kind;
            SourceId = sourceId;
            TargetId = targetId;
            Amount = amount;
        }

        public double Time { get; }
        public CombatTraceKind Kind { get; }
        public string SourceId { get; }
        public string TargetId { get; }
        public float Amount { get; }

        public override string ToString() => $"{Time:0.###}|{Kind}|{SourceId}|{TargetId}|{Amount:0.###}";
    }

    public sealed class CombatTrace : ICombatTraceSink
    {
        private readonly List<CombatTraceEntry> entries = new List<CombatTraceEntry>();
        public IReadOnlyList<CombatTraceEntry> Entries => entries;
        public void Record(CombatTraceEntry entry) => entries.Add(entry);
    }

    public sealed class CombatStats
    {
        internal CombatStats Copy() => (CombatStats)MemberwiseClone();

        public float MaximumHealth { get; set; }
        public float HealthRegeneration { get; set; }
        public float MaximumStamina { get; set; }
        public float StaminaRegeneration { get; set; }
        public float AttackDamage { get; set; }
        public float AttackSpeed { get; set; }
        public float AlchemyEfficiency { get; set; }
        public float ArcanePower { get; set; } = 1f;
        public float HolyPower { get; set; } = 1f;
        public float Discovery { get; set; }
        public float Luck { get; set; }
        public bool UsesProgressionRatings { get; set; }
        public float CriticalChance { get; set; }
        public float CriticalMultiplier { get; set; }
        public float DodgeChance { get; set; }
        public float HealingEfficiency { get; set; } = 1f;
        public float PhysicalResistance { get; set; }
        public float ArcaneResistance { get; set; }
        public float HolyResistance { get; set; }
        public float PoisonResistance { get; set; }
        public float FreezeResistance { get; set; }
        public float CurseResistance { get; set; }
        public float BleedResistance { get; set; }

        public float Resistance(DamageType type)
        {
            switch (type)
            {
                case DamageType.Physical: return PhysicalResistance;
                case DamageType.Arcane: return ArcaneResistance;
                case DamageType.Holy: return HolyResistance;
                case DamageType.Poison: return PoisonResistance;
                case DamageType.Freeze: return FreezeResistance;
                case DamageType.Curse: return CurseResistance;
                case DamageType.Bleed: return BleedResistance;
                default: return 0f;
            }
        }
    }

    public sealed class CombatantState
    {
        private CombatStats stats;

        public CombatantState(string id, CombatFaction faction, CombatStats stats, float? health = null,
            float? stamina = null, bool preventOneShot = false)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("A combatant id is required.", nameof(id));
            Id = id;
            Faction = faction;
            this.stats = stats?.Copy() ?? throw new ArgumentNullException(nameof(stats));
            PreventOneShot = preventOneShot;
            Health = Clamp(health ?? stats.MaximumHealth, 0f, stats.MaximumHealth);
            Stamina = Clamp(stamina ?? stats.MaximumStamina, 0f, stats.MaximumStamina);
            IsAlive = Health > 0f;
            IsTargetable = IsAlive;
            Modifiers = new ModifierSet();
            Modifiers.Changed += ClampModifiedResource;
        }

        public string Id { get; }
        public CombatFaction Faction { get; }
        public float MaximumHealth => GetStat(CombatStat.MaximumHealth);
        public float MaximumStamina => GetStat(CombatStat.MaximumStamina);
        public float CriticalChance => GetStat(CombatStat.CriticalChance);
        public float CriticalMultiplier => GetStat(CombatStat.CriticalDamage);
        public float Health { get; private set; }
        public float Stamina { get; private set; }
        public bool IsAlive { get; private set; }
        public bool IsTargetable { get; private set; }
        public bool PreventOneShot { get; }
        public ModifierSet Modifiers { get; }
        public uint BaseStatsVersion { get; private set; }

        private void ClampModifiedResource(CombatStat stat)
        {
            if (stat == CombatStat.MaximumHealth)
            {
                Health = Math.Min(Health, MaximumHealth);
                if (Health <= 0f)
                    Retire();
            }
            else if (stat == CombatStat.MaximumStamina)
            {
                Stamina = Math.Min(Stamina, MaximumStamina);
            }
        }

        public void UpdateBaseStats(CombatStats baseStats, bool refillResources = false)
        {
            if (baseStats == null)
                throw new ArgumentNullException(nameof(baseStats));

            UpdateBaseStatsAndResources(baseStats, refillResources ? baseStats.MaximumHealth : Health,
                refillResources ? baseStats.MaximumStamina : Stamina);
        }

        public void UpdateBaseStatsAndResources(CombatStats baseStats, float health, float stamina)
        {
            stats = baseStats?.Copy() ?? throw new ArgumentNullException(nameof(baseStats));
            BaseStatsVersion++;
            Health = Clamp(IsAlive ? health : Health, 0f, MaximumHealth);
            Stamina = Clamp(IsAlive ? stamina : Stamina, 0f, MaximumStamina);
            if (Health <= 0f)
            {
                IsAlive = false;
                IsTargetable = false;
            }
        }

        public float GetStat(CombatStat stat, CombatStats preview = null)
        {
            CombatStats stats = preview ?? this.stats;
            float value = Modifiers.Evaluate(stat, BaseStat(stat, stats));
            if (stat == CombatStat.AttackSpeed)
                value = Modifiers.Evaluate(CombatStat.ActionSpeedMultiplier, value);
            if (stat == CombatStat.MaximumHealth || stat == CombatStat.MaximumStamina)
                return Math.Max(0f, value);
            if (!stats.UsesProgressionRatings) return value;
            return stat switch
            {
                CombatStat.AttackSpeed => Clamp(value, 0f, 2.9999998f),
                CombatStat.CriticalChance => Clamp(value, 0f, .79999995f),
                CombatStat.DodgeChance => Clamp(value, 0f, .79999995f),
                CombatStat.Discovery => StatCurves.Bounded(value, 0f, .5f, 40f),
                CombatStat.CriticalDamage => Clamp(value, 1f, 3f),
                _ => value
            };
        }

        public ModifierDirection GetModifierDirections(CombatStat stat)
        {
            float baseline = BaseStat(stat, stats);
            ModifierDirection directions = Modifiers.GetDirections(stat, baseline);
            if (stat == CombatStat.AttackSpeed)
                directions |= Modifiers.GetDirections(CombatStat.ActionSpeedMultiplier, baseline);
            return directions;
        }

        public ModifierTotals GetModifierTotals(CombatStat stat)
        {
            float baseline = BaseStat(stat, stats);
            ModifierTotals totals = ModifierTotals.Neutral;
            Modifiers.AccumulateTotals(stat, baseline, ref totals);
            if (stat == CombatStat.AttackSpeed)
                Modifiers.AccumulateTotals(CombatStat.ActionSpeedMultiplier, Modifiers.Evaluate(stat, baseline), ref totals);
            return totals;
        }

        private static float BaseStat(CombatStat stat, CombatStats stats) => stat switch
        {
            CombatStat.MaximumHealth => stats.MaximumHealth,
            CombatStat.MaximumStamina => stats.MaximumStamina,
            CombatStat.HealthRegeneration => stats.HealthRegeneration,
            CombatStat.StaminaRegeneration => stats.StaminaRegeneration,
            CombatStat.AttackDamage => stats.AttackDamage,
            CombatStat.ArcanePower => stats.ArcanePower,
            CombatStat.HolyPower => stats.HolyPower,
            CombatStat.Discovery => stats.Discovery,
            CombatStat.Luck => stats.Luck,
            CombatStat.CriticalChance => stats.CriticalChance,
            CombatStat.CriticalDamage => stats.CriticalMultiplier,
            CombatStat.AttackSpeed => stats.AttackSpeed,
            CombatStat.AlchemyEfficiency => stats.AlchemyEfficiency,
            CombatStat.DodgeChance => stats.DodgeChance,
            CombatStat.HealingEfficiency => stats.HealingEfficiency,
            CombatStat.PhysicalResistance => stats.PhysicalResistance,
            CombatStat.ArcaneResistance => stats.ArcaneResistance,
            CombatStat.HolyResistance => stats.HolyResistance,
            CombatStat.PoisonResistance => stats.PoisonResistance,
            CombatStat.FreezeResistance => stats.FreezeResistance,
            CombatStat.CurseResistance => stats.CurseResistance,
            CombatStat.BleedResistance => stats.BleedResistance,
            _ => 0f
        };

        public float Resistance(DamageType type)
        {
            switch (type)
            {
                case DamageType.Physical: return GetStat(CombatStat.PhysicalResistance);
                case DamageType.Arcane: return GetStat(CombatStat.ArcaneResistance);
                case DamageType.Holy: return GetStat(CombatStat.HolyResistance);
                case DamageType.Poison: return GetStat(CombatStat.PoisonResistance);
                case DamageType.Freeze: return GetStat(CombatStat.FreezeResistance);
                case DamageType.Curse: return GetStat(CombatStat.CurseResistance);
                case DamageType.Bleed: return GetStat(CombatStat.BleedResistance);
                default: return 0f;
            }
        }

        internal void ApplyDamage(float amount)
        {
            Health = Clamp(Health - amount, 0f, MaximumHealth);
            if (Health <= 0f)
                Retire();
        }

        public void Retire()
        {
            IsAlive = false;
            IsTargetable = false;
        }

        internal void ApplyHealing(float amount) => Health = Clamp(Health + amount, 0f, MaximumHealth);
        internal void ApplyStamina(float amount) => Stamina = Clamp(Stamina + amount, 0f, MaximumStamina);

        private static float Clamp(float value, float minimum, float maximum) =>
            Math.Max(minimum, Math.Min(maximum, value));
    }

    public readonly struct DamageRequest
    {
        public DamageRequest(CombatantState source, CombatantState target, float amount, float criticalChance,
            float criticalMultiplier, DamageType damageType, bool canBeDodged = true, bool fixedAmount = false,
            float minimumAmount = 0f)
        {
            Source = source;
            Target = target;
            Amount = amount;
            CriticalChance = criticalChance;
            CriticalMultiplier = criticalMultiplier;
            DamageType = damageType;
            CanBeDodged = canBeDodged;
            FixedAmount = fixedAmount;
            MinimumAmount = minimumAmount;
        }

        public CombatantState Source { get; }
        public CombatantState Target { get; }
        public float Amount { get; }
        public float CriticalChance { get; }
        public float CriticalMultiplier { get; }
        public DamageType DamageType { get; }
        public bool CanBeDodged { get; }
        public bool FixedAmount { get; }
        public float MinimumAmount { get; }
    }

    public enum DamageOutcome { Hit, Miss, Dodge }

    public readonly struct DamageResult
    {
        public DamageResult(float amount, bool critical, DamageOutcome outcome, bool killed)
        {
            Amount = amount;
            Critical = critical;
            Outcome = outcome;
            Killed = killed;
        }
        public float Amount { get; }
        public bool Critical { get; }
        public DamageOutcome Outcome { get; }
        public bool Killed { get; }
    }

    public readonly struct HealingRequest
    {
        public HealingRequest(CombatantState source, CombatantState target, float amount, float criticalChance,
            float criticalMultiplier, bool canBeDodged = true)
        {
            Source = source;
            Target = target;
            Amount = amount;
            CriticalChance = criticalChance;
            CriticalMultiplier = criticalMultiplier;
            CanBeDodged = canBeDodged;
        }
        public CombatantState Source { get; }
        public CombatantState Target { get; }
        public float Amount { get; }
        public float CriticalChance { get; }
        public float CriticalMultiplier { get; }
        public bool CanBeDodged { get; }
    }

    public sealed class CombatResolver
    {
        private readonly IRandomSource random;
        private readonly ICombatClock clock;
        private readonly ICombatTraceSink trace;

        public CombatResolver(IRandomSource random, ICombatClock clock, ICombatTraceSink trace = null)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.trace = trace;
        }

        public DamageResult Damage(DamageRequest request)
        {
            CombatantState target = request.Target;
            if (target == null || !target.IsAlive || !target.IsTargetable
                || (request.Amount <= 0f && request.MinimumAmount <= 0f))
                return new DamageResult(0f, false, DamageOutcome.Miss, false);

            if (!request.FixedAmount && request.CanBeDodged && random.NextUnit() < Clamp01(target.GetStat(CombatStat.DodgeChance)))
            {
                Record(CombatTraceKind.Miss, request.Source, target, 0f);
                return new DamageResult(0f, false, DamageOutcome.Dodge, false);
            }

            bool critical = false;
            float damage = request.Amount;
            if (!request.FixedAmount)
            {
                critical = random.NextUnit() < Clamp01(request.CriticalChance);
                damage *= critical ? Math.Max(0f, request.CriticalMultiplier) : 1f;
                damage *= 1f - StatCurves.DamageReduction(target.Resistance(request.DamageType));
                damage = Math.Max(request.MinimumAmount, damage);
                damage *= Math.Max(0f, request.Source?.Modifiers.Evaluate(
                    CombatStat.OutgoingDamageMultiplier, 1f, request.DamageType) ?? 1f);
                damage *= Math.Max(0f, target.Modifiers.Evaluate(CombatStat.IncomingDamageMultiplier, 1f, request.DamageType));

                if (target.PreventOneShot && damage >= target.Health && target.Health > target.MaximumHealth * .9f)
                    damage = Math.Max(0f, target.Health - 1f);
            }

            float before = target.Health;
            target.ApplyDamage(damage);
            damage = before - target.Health;
            Record(CombatTraceKind.Damage, request.Source, target, damage);
            if (!target.IsAlive)
                Record(CombatTraceKind.Death, request.Source, target, 0f);
            return new DamageResult(damage, critical, DamageOutcome.Hit, !target.IsAlive);
        }

        public float Heal(HealingRequest request)
        {
            CombatantState target = request.Target;
            if (target == null || !target.IsAlive || request.Amount <= 0f)
                return 0f;

            if (request.CanBeDodged && random.NextUnit() < Clamp01(target.GetStat(CombatStat.DodgeChance)))
            {
                Record(CombatTraceKind.Miss, request.Source, target, 0f);
                return 0f;
            }

            bool critical = random.NextUnit() < Clamp01(request.CriticalChance);
            float amount = request.Amount * (critical ? Math.Max(0f, request.CriticalMultiplier) : 1f);
            amount *= Math.Max(0f, target.GetStat(CombatStat.HealingEfficiency));
            float before = target.Health;
            target.ApplyHealing(amount);
            float applied = target.Health - before;
            Record(CombatTraceKind.Heal, request.Source, target, applied);
            return applied;
        }

        public bool SpendStamina(CombatantState target, float amount)
        {
            if (target == null || !target.IsAlive || amount <= 0f)
                return false;
            float before = target.Stamina;
            target.ApplyStamina(-amount);
            Record(CombatTraceKind.Stamina, target, target, before - target.Stamina);
            return amount > before;
        }

        public void RestoreStamina(CombatantState target, float amount)
        {
            if (target != null && target.IsAlive && amount > 0f)
                target.ApplyStamina(amount);
        }

        public float RestoreHealth(CombatantState target, float amount)
        {
            if (target == null || !target.IsAlive || amount <= 0f)
                return 0f;

            float before = target.Health;
            target.ApplyHealing(amount);
            return target.Health - before;
        }

        public void Regenerate(CombatantState target, float seconds, CombatActivity activity = CombatActivity.Normal)
        {
            if (target == null || !target.IsAlive || seconds <= 0f)
                return;
            float beforeHealth = target.Health;
            float beforeStamina = target.Stamina;
            float healthMultiplier = activity switch
            {
                CombatActivity.Recovering => .5f,
                _ => 1f
            };
            float staminaMultiplier = activity switch
            {
                CombatActivity.Normal => .5f,
                CombatActivity.Resting => 2f,
                _ => 1f
            };
            target.ApplyHealing(target.GetStat(CombatStat.HealthRegeneration) * (seconds * healthMultiplier));
            target.ApplyStamina(target.GetStat(CombatStat.StaminaRegeneration) * (seconds * staminaMultiplier));
            float restored = target.Health - beforeHealth + target.Stamina - beforeStamina;
            if (restored > 0f)
                Record(CombatTraceKind.Regeneration, target, target, restored);
        }

        private void Record(CombatTraceKind kind, CombatantState source, CombatantState target, float amount) =>
            trace?.Record(new CombatTraceEntry(clock.Now, kind, source?.Id, target?.Id, amount));

        private static float Clamp01(float value) => Clamp(value, 0f, 1f);
        private static float Clamp(float value, float minimum, float maximum) => Math.Max(minimum, Math.Min(maximum, value));
    }

    public enum CombatActivity { Normal, Recovering, Resting, Ascending }

    public sealed class BattleSimulator
    {
        private readonly CombatResolver resolver;
        private readonly ManualCombatClock clock;

        public BattleSimulator(CombatResolver resolver, ManualCombatClock clock)
        {
            this.resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        public CombatantState RunDuel(CombatantState first, CombatantState second, int maximumTurns = 1000)
        {
            if (first == null || second == null)
                throw new ArgumentNullException(first == null ? nameof(first) : nameof(second));

            for (int turn = 0; turn < maximumTurns && first.IsAlive && second.IsAlive; turn++)
            {
                CombatantState attacker = turn % 2 == 0 ? first : second;
                CombatantState target = turn % 2 == 0 ? second : first;
                resolver.Damage(new DamageRequest(attacker, target, attacker.GetStat(CombatStat.AttackDamage),
                    attacker.CriticalChance, attacker.CriticalMultiplier, DamageType.Physical));
                clock.Advance(1d);
            }

            return first.IsAlive ? first : second.IsAlive ? second : null;
        }
    }
}
