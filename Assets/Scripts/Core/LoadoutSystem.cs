using System;
using System.Collections.Generic;
using OverlayHeroes.Combat;
using OverlayHeroes.Runtime;

namespace OverlayHeroes.Loadouts
{
    public enum EffectActivation { Passive, Triggered, Active }
    public enum ItemAffixKind { Prefix, Suffix }

    public sealed class EffectDefinition
    {
        public EffectDefinition(string id, string localizationKey, EffectActivation activation,
            IReadOnlyList<CombatModifier> modifiers, double cooldownSeconds = 0d, int charges = 0)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("An effect id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(localizationKey)) throw new ArgumentException("A localization key is required.", nameof(localizationKey));
            if (cooldownSeconds < 0d || charges < 0) throw new ArgumentOutOfRangeException();
            Id = id;
            LocalizationKey = localizationKey;
            Activation = activation;
            Modifiers = modifiers ?? Array.Empty<CombatModifier>();
            CooldownSeconds = cooldownSeconds;
            Charges = charges;
        }

        public string Id { get; }
        public string LocalizationKey { get; }
        public EffectActivation Activation { get; }
        public IReadOnlyList<CombatModifier> Modifiers { get; }
        public double CooldownSeconds { get; }
        public int Charges { get; }
    }

    public sealed class TarotDefinition
    {
        public const int MaxRank = 6;
        private readonly TarotRankDefinition[] ranks;

        public TarotDefinition(EffectDefinition effect)
        {
            ranks = new[] { new TarotRankDefinition(effect) };
        }

        private TarotDefinition(TarotRankDefinition rank) => ranks = new[] { rank };

        public TarotDefinition AtRank(int rank) => new TarotDefinition(GetRank(rank));

        public TarotDefinition(TarotMilestone unlock, IReadOnlyList<TarotRankDefinition> ranks)
        {
            Unlock = unlock ?? throw new ArgumentNullException(nameof(unlock));
            if (ranks == null || ranks.Count != MaxRank)
                throw new ArgumentException($"Tarot cards require {MaxRank} ranks.", nameof(ranks));
            this.ranks = new TarotRankDefinition[MaxRank];
            TarotMilestone previous = null;
            for (int index = 0; index < MaxRank; index++)
            {
                TarotRankDefinition rank = ranks[index] ?? throw new ArgumentException("Missing tarot rank.", nameof(ranks));
                TarotMilestone milestone = rank.Milestone;
                if (index == 0 ? milestone != null : milestone == null)
                    throw new ArgumentException("Only ranks above one require a rank milestone.", nameof(ranks));
                if (previous != null && (!previous.SameCondition(milestone) || milestone.Count <= previous.Count))
                    throw new ArgumentException("Rank milestones must use the same condition and increasing thresholds.", nameof(ranks));
                if (index > 0 && rank.Effect.Id != this.ranks[0].Effect.Id)
                    throw new ArgumentException("All ranks must use the same card ID.", nameof(ranks));
                this.ranks[index] = rank;
                previous = milestone;
            }
        }

        public string Id => Effect.Id;
        public string LocalizationKey => Effect.LocalizationKey;
        public EffectDefinition Effect => ranks[0].Effect;
        public TarotMilestone Unlock { get; }
        public int RankCount => ranks.Length;

        public TarotRankDefinition GetRank(int rank)
        {
            if (rank < 1 || rank > ranks.Length) throw new ArgumentOutOfRangeException(nameof(rank));
            return ranks[rank - 1];
        }
    }

    public enum TarotTarget { HeroParty, EnemyParty }

    public enum TarotEffectTrigger
    {
        Always, TargetHealthAbove, TargetHealthBelow, MinimumLivingHeroes,
        FirstHeroDeath, FirstEnemyDeath, EncounterInterval, EnemyCombatTime,
        EncounterStarted, EachEnemyDeath
    }

    public enum TarotEffectKind { StatModifiers, DamageDealtMultiplier, DamageTakenMultiplier, RestoreHealthFraction }

    public sealed class TarotRankDefinition
    {
        public TarotRankDefinition(EffectDefinition effect, TarotMilestone milestone = null,
            TarotTarget target = TarotTarget.HeroParty, TarotEffectTrigger trigger = TarotEffectTrigger.Always,
            TarotEffectKind kind = TarotEffectKind.StatModifiers, float triggerThreshold = 0f,
            float magnitude = 0f, int maxStacks = 1, DamageType? damageType = null)
        {
            Effect = effect ?? throw new ArgumentNullException(nameof(effect));
            if (maxStacks < 1) throw new ArgumentOutOfRangeException(nameof(maxStacks));
            Milestone = milestone;
            Target = target;
            Trigger = trigger;
            Kind = kind;
            TriggerThreshold = triggerThreshold;
            Magnitude = magnitude;
            MaxStacks = maxStacks;
            DamageType = damageType;
        }

        public EffectDefinition Effect { get; }
        public TarotMilestone Milestone { get; }
        public TarotTarget Target { get; }
        public TarotEffectTrigger Trigger { get; }
        public TarotEffectKind Kind { get; }
        public float TriggerThreshold { get; }
        public float Magnitude { get; }
        public int MaxStacks { get; }
        public DamageType? DamageType { get; }
    }

    public enum TarotMilestoneMetric
    {
        WaveClears, Dodges, TypedHits, AllStartingHeroesAboveHealth, SurvivorBelowHealth,
        HeroLevelReached, DeathlessWaveClears, DistinctHeroesRecruited,
        WaveClearsWithMinimumSurvivors, WaveClearsWithExactSurvivors,
        WaveClearsWithinTime, EnemyPhysicalHitsSurvived, CriticalHits, WaveClearsWithEnemyCritical,
        DeathlessWaveClearsWithLowHealth, TaggedEnemyKills, WaveClearsAtLeastTime,
        EffectiveAllyHealsReceived, WaveClearsWithHarmfulStatusTypes, ZonesCleared,
        EnemyKills, EnteredNewGamePlus, NewGamePlusWaveClears
    }

    public sealed class TarotMilestone
    {
        public TarotMilestone(TarotMilestoneMetric metric, int count, float conditionThreshold = 0f,
            EnemyTags? enemyTag = null, DamageType? damageType = null)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            if ((metric == TarotMilestoneMetric.TaggedEnemyKills) != enemyTag.HasValue)
                throw new ArgumentException("Tagged kills require an enemy tag.", nameof(enemyTag));
            if ((metric == TarotMilestoneMetric.TypedHits) != damageType.HasValue)
                throw new ArgumentException("Typed hits require a damage type.", nameof(damageType));
            Metric = metric;
            Count = count;
            ConditionThreshold = conditionThreshold;
            EnemyTag = enemyTag;
            DamageType = damageType;
        }

        public TarotMilestoneMetric Metric { get; }
        public int Count { get; }
        public float ConditionThreshold { get; }
        public EnemyTags? EnemyTag { get; }
        public DamageType? DamageType { get; }

        internal bool SameCondition(TarotMilestone other) =>
            Metric == other.Metric && ConditionThreshold == other.ConditionThreshold &&
            EnemyTag == other.EnemyTag && DamageType == other.DamageType;
    }

    public sealed class TarotCatalog
    {
        private readonly List<TarotDefinition> definitions;
        public TarotCatalog(IReadOnlyList<TarotDefinition> definitions)
        {
            if (definitions == null) throw new ArgumentNullException(nameof(definitions));
            this.definitions = new List<TarotDefinition>();
            foreach (TarotDefinition definition in definitions)
            {
                if (definition == null) throw new ArgumentException("Tarot definitions cannot be null.", nameof(definitions));
                if (this.definitions.Exists(existing => existing.Id == definition.Id))
                    throw new ArgumentException($"Duplicate tarot id '{definition.Id}'.", nameof(definitions));
                this.definitions.Add(definition);
            }
        }
        public IReadOnlyList<TarotDefinition> Definitions => definitions;
        public TarotDefinition Find(string id) => definitions.Find(card => card.Id == id);
    }

    public sealed class TarotCollection
    {
        private readonly TarotCatalog catalog;
        private readonly List<TarotDefinition> unlocked = new List<TarotDefinition>();
        public TarotCollection(TarotCatalog catalog) => this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        public IReadOnlyList<TarotDefinition> Unlocked => unlocked;
        public bool Unlock(string cardId)
        {
            TarotDefinition card = catalog.Find(cardId);
            if (card == null) return false;
            if (unlocked.Exists(existing => existing.Id == cardId)) return false;
            unlocked.Add(card);
            return true;
        }
        public bool IsUnlocked(string id) => unlocked.Exists(card => card.Id == id);
    }

    public sealed class ItemBaseDefinition
    {
        public ItemBaseDefinition(string id, string localizationKey, IReadOnlyList<CombatModifier> modifiers,
            ItemTemplate template = null)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(localizationKey))
                throw new ArgumentException("Item definition id and localization key are required.");
            Id = id;
            LocalizationKey = localizationKey;
            Modifiers = modifiers ?? Array.Empty<CombatModifier>();
            Template = template;
        }
        public string Id { get; }
        public string LocalizationKey { get; }
        public IReadOnlyList<CombatModifier> Modifiers { get; }
        public ItemTemplate Template { get; }
    }

    public sealed class ItemAffixDefinition
    {
        public ItemAffixDefinition(string id, string localizationKey, ItemAffixKind kind,
            IReadOnlyList<CombatModifier> modifiers)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(localizationKey))
                throw new ArgumentException("Affix id and localization key are required.");
            Id = id; LocalizationKey = localizationKey; Kind = kind;
            Modifiers = modifiers ?? Array.Empty<CombatModifier>();
        }
        public string Id { get; }
        public string LocalizationKey { get; }
        public ItemAffixKind Kind { get; }
        public IReadOnlyList<CombatModifier> Modifiers { get; }
    }

    public sealed class ItemCatalog
    {
        public ItemCatalog(IReadOnlyList<ItemBaseDefinition> baseItems,
            IReadOnlyList<ItemAffixDefinition> prefixes, IReadOnlyList<ItemAffixDefinition> suffixes)
        {
            BaseItems = CopyRequired(baseItems, nameof(baseItems));
            Prefixes = CopyOptional(prefixes, ItemAffixKind.Prefix, nameof(prefixes));
            Suffixes = CopyOptional(suffixes, ItemAffixKind.Suffix, nameof(suffixes));
        }

        public IReadOnlyList<ItemBaseDefinition> BaseItems { get; }
        public IReadOnlyList<ItemAffixDefinition> Prefixes { get; }
        public IReadOnlyList<ItemAffixDefinition> Suffixes { get; }

        public ItemBaseDefinition FindBase(string id)
        {
            foreach (ItemBaseDefinition definition in BaseItems)
                if (definition.Id == id) return definition;
            return null;
        }

        private static IReadOnlyList<ItemBaseDefinition> CopyRequired(IReadOnlyList<ItemBaseDefinition> source, string name)
        {
            if (source == null || source.Count == 0) throw new ArgumentException("At least one base item is required.", name);
            var result = new List<ItemBaseDefinition>();
            foreach (ItemBaseDefinition definition in source)
            {
                if (definition == null) throw new ArgumentException("Item definitions cannot be null.", name);
                if (result.Exists(existing => existing.Id == definition.Id)) throw new ArgumentException($"Duplicate item id '{definition.Id}'.", name);
                result.Add(definition);
            }
            return result;
        }

        private static IReadOnlyList<ItemAffixDefinition> CopyOptional(IReadOnlyList<ItemAffixDefinition> source,
            ItemAffixKind kind, string name)
        {
            var result = new List<ItemAffixDefinition>();
            if (source == null) return result;
            foreach (ItemAffixDefinition definition in source)
            {
                if (definition == null || definition.Kind != kind) throw new ArgumentException($"{name} contains the wrong affix kind.", name);
                if (result.Exists(existing => existing.Id == definition.Id)) throw new ArgumentException($"Duplicate affix id '{definition.Id}'.", name);
                result.Add(definition);
            }
            return result;
        }
    }

    public sealed class ModifierLoadout : IDisposable
    {
        private readonly ModifierSet target;
        private readonly EffectDefinition[] equipped;
        private readonly List<IDisposable>[] handles;

        public ModifierLoadout(int slotCount, ModifierSet target)
        {
            if (slotCount < 1) throw new ArgumentOutOfRangeException(nameof(slotCount));
            this.target = target ?? throw new ArgumentNullException(nameof(target));
            equipped = new EffectDefinition[slotCount];
            handles = new List<IDisposable>[slotCount];
        }

        public int SlotCount => equipped.Length;
        public EffectDefinition Get(int slot) { ValidateSlot(slot); return equipped[slot]; }

        public void Equip(int slot, EffectDefinition definition) => Equip(slot, definition, null, null);

        internal void Equip(int slot, EffectDefinition definition, DamageType? damageType, Func<bool> condition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            Unequip(slot);
            equipped[slot] = definition;
            handles[slot] = new List<IDisposable>();
            if (definition.Activation != EffectActivation.Passive) return;
            foreach (CombatModifier modifier in definition.Modifiers)
                handles[slot].Add(target.Apply(modifier, damageType, condition));
        }

        public void Unequip(int slot)
        {
            ValidateSlot(slot);
            if (handles[slot] != null)
                foreach (IDisposable handle in handles[slot]) handle.Dispose();
            handles[slot] = null;
            equipped[slot] = null;
        }

        public void Dispose()
        {
            for (int slot = 0; slot < equipped.Length; slot++) Unequip(slot);
        }

        private void ValidateSlot(int slot)
        {
            if (slot < 0 || slot >= equipped.Length) throw new ArgumentOutOfRangeException(nameof(slot));
        }
    }

    public sealed class PartyTarotLoadout : IDisposable
    {
        private readonly TarotDefinition[] equipped;
        private readonly EffectDefinition[] appliedEffects;
        private readonly int[] stacks;
        private readonly Dictionary<ModifierSet, Member> members = new Dictionary<ModifierSet, Member>();
        private bool encounterActive;
        private bool firstEnemyDefeated;
        private bool firstHeroDefeated;
        private double combatSeconds;

        public PartyTarotLoadout(int slotCount)
        {
            if (slotCount < 1) throw new ArgumentOutOfRangeException(nameof(slotCount));
            equipped = new TarotDefinition[slotCount];
            appliedEffects = new EffectDefinition[slotCount];
            stacks = new int[slotCount];
        }

        public void AddHero(ModifierSet hero) => AddMember(TarotTarget.HeroParty, hero);
        public void AddHero(CombatantState hero, Action<float> restoreHealth = null) =>
            AddMember(TarotTarget.HeroParty, hero.Modifiers, hero, restoreHealth);

        public void AddEnemy(CombatantState enemy) => AddMember(TarotTarget.EnemyParty, enemy.Modifiers, enemy);

        public void RemoveHero(ModifierSet hero) => RemoveMember(hero, TarotTarget.HeroParty);
        public void RemoveEnemy(ModifierSet enemy) => RemoveMember(enemy, TarotTarget.EnemyParty);

        private void AddMember(TarotTarget target, ModifierSet modifiers, CombatantState combatant = null,
            Action<float> restoreHealth = null)
        {
            if (modifiers == null) throw new ArgumentNullException(nameof(modifiers));
            if (members.ContainsKey(modifiers)) return;
            var member = new Member(target, new ModifierLoadout(equipped.Length, modifiers), combatant, restoreHealth)
            {
                JoinedAt = combatSeconds
            };
            members.Add(modifiers, member);
            for (int slot = 0; slot < equipped.Length; slot++)
                ApplyToMember(slot, member);
        }

        private void RemoveMember(ModifierSet modifiers, TarotTarget target)
        {
            if (modifiers != null && members.TryGetValue(modifiers, out Member member) && member.Target == target)
            {
                members.Remove(modifiers);
                member.Loadout.Dispose();
            }
        }

        public void BeginEncounter()
        {
            EndEncounter();
            encounterActive = true;
            foreach (Member member in members.Values)
                member.JoinedAt = 0d;

            for (int slot = 0; slot < equipped.Length; slot++)
            {
                TarotRankDefinition rank = equipped[slot]?.GetRank(1);
                if (rank == null) continue;
                if (IsContinuous(rank.Trigger))
                    RefreshSlot(slot);
                else if (rank.Trigger == TarotEffectTrigger.EncounterStarted)
                {
                    if (rank.Kind == TarotEffectKind.RestoreHealthFraction)
                    {
                        foreach (Member member in new List<Member>(members.Values))
                            if (encounterActive && member.Target == rank.Target && member.Combatant?.IsAlive == true)
                                member.RestoreHealth(rank.Magnitude);
                    }
                    else
                        AddStacks(slot, 1);
                }
            }
        }

        public void AdvanceEncounter(double seconds)
        {
            if (!encounterActive || !(seconds > 0d) || double.IsInfinity(seconds)) return;
            double previous = combatSeconds;
            combatSeconds += seconds;
            for (int slot = 0; slot < equipped.Length; slot++)
            {
                TarotRankDefinition rank = equipped[slot]?.GetRank(1);
                if (rank?.Trigger != TarotEffectTrigger.EncounterInterval || !(rank.TriggerThreshold > 0f)) continue;

                double intervals = Math.Floor(combatSeconds / rank.TriggerThreshold) -
                    Math.Floor(previous / rank.TriggerThreshold);
                AddStacks(slot, (int)Math.Min(rank.MaxStacks - stacks[slot], intervals));
            }
        }

        public void OnEnemyDefeated()
        {
            if (!encounterActive) return;
            if (!firstEnemyDefeated)
            {
                firstEnemyDefeated = true;
                Trigger(TarotEffectTrigger.FirstEnemyDeath);
            }
            Trigger(TarotEffectTrigger.EachEnemyDeath);
        }

        public void OnHeroDefeated()
        {
            if (!encounterActive || firstHeroDefeated) return;
            firstHeroDefeated = true;
            Trigger(TarotEffectTrigger.FirstHeroDeath);
        }

        private void Trigger(TarotEffectTrigger trigger)
        {
            for (int slot = 0; slot < equipped.Length; slot++)
                if (equipped[slot]?.GetRank(1).Trigger == trigger)
                    AddStacks(slot, 1);
        }

        private void AddStacks(int slot, int count)
        {
            int added = Math.Min(equipped[slot].GetRank(1).MaxStacks - stacks[slot], count);
            if (added <= 0) return;
            stacks[slot] += added;
            RefreshSlot(slot);
        }

        public void EndEncounter()
        {
            encounterActive = firstEnemyDefeated = firstHeroDefeated = false;
            combatSeconds = 0d;
            for (int slot = 0; slot < equipped.Length; slot++)
            {
                stacks[slot] = 0;
                if (equipped[slot]?.GetRank(1).Trigger != TarotEffectTrigger.Always)
                    RefreshSlot(slot);
            }
        }

        public void Equip(int slot, TarotDefinition card)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));
            ValidateSlot(slot);
            equipped[slot] = card;
            stacks[slot] = 0;
            RefreshSlot(slot);
        }

        public void Unequip(int slot)
        {
            ValidateSlot(slot);
            equipped[slot] = null;
            stacks[slot] = 0;
            RefreshSlot(slot);
        }

        private void RefreshSlot(int slot)
        {
            TarotRankDefinition rank = equipped[slot]?.GetRank(1);
            appliedEffects[slot] = null;
            if (rank != null && (rank.Trigger == TarotEffectTrigger.Always ||
                (encounterActive && (IsContinuous(rank.Trigger) || stacks[slot] > 0))))
                appliedEffects[slot] = CreateEffect(rank, Math.Max(1, stacks[slot]));

            foreach (Member member in members.Values)
                ApplyToMember(slot, member);
        }

        private void ApplyToMember(int slot, Member member)
        {
            EffectDefinition effect = appliedEffects[slot];
            TarotRankDefinition rank = equipped[slot]?.GetRank(1);
            if (effect == null || rank.Target != member.Target)
            {
                member.Loadout.Unequip(slot);
                return;
            }

            Func<bool> condition = rank.Trigger switch
            {
                TarotEffectTrigger.TargetHealthAbove => () => member.HealthFraction > rank.TriggerThreshold,
                TarotEffectTrigger.TargetHealthBelow => () => member.HealthFraction < rank.TriggerThreshold,
                TarotEffectTrigger.MinimumLivingHeroes => () => LivingHeroCount() >= rank.TriggerThreshold,
                TarotEffectTrigger.EnemyCombatTime => () => combatSeconds - member.JoinedAt >= rank.TriggerThreshold,
                _ => null
            };
            member.Loadout.Equip(slot, effect, rank.DamageType, condition);
        }

        private int LivingHeroCount()
        {
            int count = 0;
            foreach (Member member in members.Values)
                if (member.Target == TarotTarget.HeroParty && (member.Combatant?.IsAlive ?? true))
                    count++;
            return count;
        }

        private static bool IsContinuous(TarotEffectTrigger trigger) => trigger == TarotEffectTrigger.TargetHealthAbove ||
            trigger == TarotEffectTrigger.TargetHealthBelow || trigger == TarotEffectTrigger.MinimumLivingHeroes ||
            trigger == TarotEffectTrigger.EnemyCombatTime;

        private static EffectDefinition CreateEffect(TarotRankDefinition rank, int count)
        {
            EffectDefinition effect = rank.Effect;
            switch (rank.Kind)
            {
                case TarotEffectKind.StatModifiers:
                    if (rank.Trigger == TarotEffectTrigger.Always || effect.Activation == EffectActivation.Active)
                        return effect;

                    var modifiers = new List<CombatModifier>(effect.Modifiers.Count);
                    foreach (CombatModifier modifier in effect.Modifiers)
                    {
                        float value = modifier.Operation switch
                        {
                            ModifierOperation.Multiply => ScaleMultiplier(modifier.Value, count),
                            ModifierOperation.Add => modifier.Value * count,
                            _ => modifier.Value
                        };
                        modifiers.Add(new CombatModifier(modifier.SourceId, modifier.Stat, modifier.Operation, value,
                            modifier.StackingGroup, modifier.StackingPolicy));
                    }
                    return new EffectDefinition(effect.Id, effect.LocalizationKey, EffectActivation.Passive, modifiers);
                case TarotEffectKind.DamageDealtMultiplier:
                case TarotEffectKind.DamageTakenMultiplier:
                    CombatStat stat = rank.Kind == TarotEffectKind.DamageDealtMultiplier
                        ? CombatStat.OutgoingDamageMultiplier : CombatStat.IncomingDamageMultiplier;
                    var damage = new CombatModifier(effect.Id, stat, ModifierOperation.Multiply,
                        ScaleMultiplier(rank.Magnitude, count), effect.Id, ModifierStackingPolicy.Stack);
                    return new EffectDefinition(effect.Id, effect.LocalizationKey, EffectActivation.Passive, new[] { damage });
                default:
                    return null;
            }
        }

        private static float ScaleMultiplier(float factor, int count) => 1f + (factor - 1f) * count;

        private void ValidateSlot(int slot)
        {
            if (slot < 0 || slot >= equipped.Length) throw new ArgumentOutOfRangeException(nameof(slot));
        }

        public TarotDefinition Get(int slot) => equipped[slot];

        public void Dispose()
        {
            foreach (Member member in members.Values)
                member.Loadout.Dispose();
            members.Clear();
            EndEncounter();
        }

        private sealed class Member
        {
            private readonly Action<float> restoreHealth;

            public Member(TarotTarget target, ModifierLoadout loadout, CombatantState combatant, Action<float> restoreHealth)
            {
                Target = target;
                Loadout = loadout;
                Combatant = combatant;
                this.restoreHealth = restoreHealth;
            }

            public TarotTarget Target { get; }
            public ModifierLoadout Loadout { get; }
            public CombatantState Combatant { get; }
            public double JoinedAt { get; set; }

            public float HealthFraction => Combatant != null && Combatant.MaximumHealth > 0f
                ? Combatant.Health / Combatant.MaximumHealth : 0f;

            public void RestoreHealth(float fraction)
            {
                float amount = Math.Max(0f, Combatant.MaximumHealth * fraction);
                if (restoreHealth != null)
                    restoreHealth(amount);
                else
                    Combatant.ApplyHealing(amount);
            }
        }
    }

    public sealed class ActiveEffectState : IDisposable
    {
        private readonly EffectDefinition definition;
        private readonly List<IDisposable> handles = new List<IDisposable>();
        private int chargesUsed;
        private double readyAt;

        public ActiveEffectState(EffectDefinition definition) =>
            this.definition = definition ?? throw new ArgumentNullException(nameof(definition));

        public int RemainingCharges => definition.Charges == 0 ? int.MaxValue : definition.Charges - chargesUsed;

        public bool TryActivate(double now, ModifierSet target)
        {
            if (definition.Activation == EffectActivation.Passive || now < readyAt || RemainingCharges <= 0)
                return false;
            Clear();
            foreach (CombatModifier modifier in definition.Modifiers) handles.Add(target.Apply(modifier));
            chargesUsed++;
            readyAt = now + definition.CooldownSeconds;
            return true;
        }

        public void Clear()
        {
            foreach (IDisposable handle in handles) handle.Dispose();
            handles.Clear();
        }

        public void Dispose() => Clear();
    }
}
