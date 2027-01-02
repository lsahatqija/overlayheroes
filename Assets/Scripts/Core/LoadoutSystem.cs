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

        public void Equip(int slot, EffectDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            Unequip(slot);
            equipped[slot] = definition;
            handles[slot] = new List<IDisposable>();
            if (definition.Activation != EffectActivation.Passive) return;
            foreach (CombatModifier modifier in definition.Modifiers)
                handles[slot].Add(target.Apply(modifier));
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
        private readonly Dictionary<ModifierSet, ModifierLoadout> heroes = new Dictionary<ModifierSet, ModifierLoadout>();

        private readonly Dictionary<ModifierSet, ModifierLoadout> enemies = new Dictionary<ModifierSet, ModifierLoadout>();
        private readonly EffectDefinition[] activeEnemyEffects;
        private bool enemyDeathTriggered;

        public PartyTarotLoadout(int slotCount)
        {
            if (slotCount < 1) throw new ArgumentOutOfRangeException(nameof(slotCount));
            equipped = new TarotDefinition[slotCount];
            activeEnemyEffects = new EffectDefinition[slotCount];
        }

        public void AddEnemy(ModifierSet enemy)
        {
            if (enemies.ContainsKey(enemy)) return;
            var loadout = new ModifierLoadout(equipped.Length, enemy);
            enemies.Add(enemy, loadout);
            for (int slot = 0; slot < equipped.Length; slot++)
                if (activeEnemyEffects[slot] != null) loadout.Equip(slot, activeEnemyEffects[slot]);
        }

        public void RemoveEnemy(ModifierSet enemy)
        {
            if (enemy != null && enemies.TryGetValue(enemy, out ModifierLoadout loadout))
            {
                loadout.Dispose();
                enemies.Remove(enemy);
            }
        }

        public void OnFirstEnemyDeath()
        {
            if (enemyDeathTriggered) return;
            enemyDeathTriggered = true;
            for (int slot = 0; slot < equipped.Length; slot++)
            {
                TarotRankDefinition rank = equipped[slot]?.GetRank(1);
                if (rank == null || rank.Target != TarotTarget.EnemyParty ||
                    rank.Trigger != TarotEffectTrigger.FirstEnemyDeath ||
                    rank.Kind != TarotEffectKind.DamageDealtMultiplier || rank.DamageType.HasValue)
                    continue;

                var modifier = new CombatModifier(rank.Effect.Id, CombatStat.OutgoingDamageMultiplier,
                    ModifierOperation.Multiply, rank.Magnitude, rank.Effect.Id, ModifierStackingPolicy.Stack);
                var effect = new EffectDefinition(rank.Effect.Id, rank.Effect.LocalizationKey,
                    EffectActivation.Passive, new[] { modifier });
                activeEnemyEffects[slot] = effect;
                foreach (ModifierLoadout loadout in enemies.Values) loadout.Equip(slot, effect);
            }
        }

        public void EndEncounter()
        {
            enemyDeathTriggered = false;
            for (int slot = 0; slot < equipped.Length; slot++) ClearEnemyEffect(slot);
        }

        private void ClearEnemyEffect(int slot)
        {
            activeEnemyEffects[slot] = null;
            foreach (ModifierLoadout loadout in enemies.Values) loadout.Unequip(slot);
        }

        public void AddHero(ModifierSet hero)
        {
            if (hero == null) throw new ArgumentNullException(nameof(hero));
            if (heroes.ContainsKey(hero)) return;
            var loadout = new ModifierLoadout(equipped.Length, hero);
            heroes.Add(hero, loadout);
            for (int slot = 0; slot < equipped.Length; slot++)
                if (equipped[slot]?.GetRank(1).Target == TarotTarget.HeroParty) loadout.Equip(slot, equipped[slot].Effect);
        }

        public void RemoveHero(ModifierSet hero)
        {
            if (hero != null && heroes.TryGetValue(hero, out ModifierLoadout loadout))
            { loadout.Dispose(); heroes.Remove(hero); }
        }

        public void Equip(int slot, TarotDefinition card)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));
            if (slot < 0 || slot >= equipped.Length) throw new ArgumentOutOfRangeException(nameof(slot));
            Unequip(slot);
            equipped[slot] = card;
            if (card.GetRank(1).Target == TarotTarget.HeroParty)
                foreach (ModifierLoadout loadout in heroes.Values) loadout.Equip(slot, card.Effect);
        }

        public void Unequip(int slot)
        {
            if (slot < 0 || slot >= equipped.Length) throw new ArgumentOutOfRangeException(nameof(slot));
            equipped[slot] = null;
            foreach (ModifierLoadout loadout in heroes.Values) loadout.Unequip(slot);
            ClearEnemyEffect(slot);
        }

        public TarotDefinition Get(int slot) => equipped[slot];
        public void Dispose()
        {
            EndEncounter();
            enemies.Clear();
            foreach (ModifierLoadout loadout in heroes.Values) loadout.Dispose();
            heroes.Clear();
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
