using System;
using System.Collections.Generic;
using System.Linq;
using OverlayHeroes.Combat;
using OverlayHeroes.Loadouts;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    [Serializable]
    public sealed class ItemDropSettings
    {
        [Range(0f, 1f), Tooltip("Flat item drop chance added after scaling Discovery.")] public float baseDropChance = 0.10f;
        [Range(0.0001f, 1f)] public float uncreditedDiscovery = 0.001f;
        [Min(0f)] public float discoveryMultiplier = 1f;
        [Min(0f)] public float luckRarityBonus = 0.002f;
        [Range(0f, 1f)] public float uncommonChance = 0.25f;
        [Range(0f, 1f)] public float rareChance = 0.09f;
        [Range(0f, 1f)] public float epicChance = 0.025f;
        [Range(0f, 1f)] public float legendaryChance = 0.005f;
    }

    internal readonly struct DropStats
    {
        internal readonly float Discovery;
        internal readonly float Luck;

        internal DropStats(float discovery, float luck)
        {
            Discovery = discovery;
            Luck = luck;
        }

        internal static DropStats Read(Hero hero) => new DropStats(
            hero.CombatantState.GetStat(CombatStat.Discovery),
            hero.CombatantState.GetStat(CombatStat.Luck));
    }

    internal readonly struct EnemyDropInput
    {
        internal readonly EnemyClass Enemy;
        internal readonly int Level;
        internal readonly DropStats? Credit;

        internal EnemyDropInput(EnemyClass enemy, int level, DropStats? credit)
        {
            Enemy = enemy;
            Level = Mathf.Max(1, level);
            Credit = credit;
        }
    }

    internal sealed class CombatItemDrops
    {
        readonly ItemCatalog catalog;
        readonly ItemDropSettings settings;
        readonly IRandomSource random;
        readonly ItemGenerator generator;
        internal IReadOnlyList<ItemBaseAsset> HeroItems { get; }
        readonly Dictionary<(EnemyClass, ItemRarity), string[]> ordinaryTemplates =
            new Dictionary<(EnemyClass, ItemRarity), string[]>();

        internal CombatItemDrops(ItemCatalog catalog, ItemDropSettings settings, IRandomSource random,
            IReadOnlyDictionary<string, EnemyClass> dropSources = null, IReadOnlyList<ItemBaseAsset> heroItems = null)
        {
            this.catalog = catalog;
            this.settings = settings;
            this.random = random;
            generator = new ItemGenerator(catalog, random);
            HeroItems = heroItems ?? Array.Empty<ItemBaseAsset>();
            var sources = dropSources == null
                ? new[] { EnemyClass.None }
                : dropSources.Values.Append(EnemyClass.None).Distinct().ToArray();
            for (ItemRarity rarity = ItemRarity.Common; rarity <= ItemRarity.Legendary; rarity++)
            {
                ItemRarity tier = rarity;
                var eligible = catalog.BaseItems.Where(item =>
                    item.Template != null && !item.Template.ExcludeFromOrdinaryDrops &&
                    item.Template.TryGetTier(tier, out _))
                    .Select(item => (item.Id, Source: dropSources != null && dropSources.TryGetValue(item.Id, out var source)
                        ? source : EnemyClass.None))
                    .ToArray();
                foreach (EnemyClass enemy in sources)
                    ordinaryTemplates.Add((enemy, tier), eligible
                        .Where(item => item.Source == EnemyClass.None || item.Source == enemy)
                        .Select(item => item.Id).ToArray());
            }
        }

        internal RolledItem Roll(EnemyDropInput input)
        {
            float draw = random.NextUnit();
            float chance = Mathf.Clamp01(settings.baseDropChance + (input.Credit?.Discovery ?? settings.uncreditedDiscovery)
                * settings.discoveryMultiplier);
            if (!Passes(draw, chance))
                return null;

            return GenerateOrdinary(input, guarantee: false);
        }

        internal RolledItem GenerateGuaranteed(EnemyDropInput input) => GenerateOrdinary(input, guarantee: true);

        internal RolledItem[] GenerateChaosItems(int level)
        {
            // Each authored item/tier pair gets one entry, regardless of its usual source.
            var pool = new List<(string Id, ItemRarity Rarity)>();
            foreach (var item in catalog.BaseItems)
                for (var tier = ItemRarity.Common; tier <= ItemRarity.Unique; tier++)
                    if (item.Template?.TryGetTier(tier, out _) == true)
                        pool.Add((item.Id, tier));

            if (pool.Count == 0)
                return Array.Empty<RolledItem>();

            var rewards = new RolledItem[10];
            for (int i = 0; i < rewards.Length; i++)
            {
                var (id, rarity) = pool[Mathf.Min(pool.Count - 1, (int)(random.NextUnit() * pool.Count))];
                rewards[i] = rarity == ItemRarity.Unique
                    ? generator.GenerateUnique(id, level)
                    : generator.GenerateOrdinary(id, rarity, level);
            }
            return rewards;
        }

        private RolledItem GenerateOrdinary(EnemyDropInput input, bool guarantee)
        {
            ItemRarity rarity = RollRarity(input.Credit?.Luck ?? 0f, random.NextUnit());
            // A catalog may omit tiers while content is being authored.
            while (rarity > ItemRarity.Common && Candidates(input.Enemy, rarity).Length == 0)
                rarity--;
            if (guarantee)
                while (rarity < ItemRarity.Legendary && Candidates(input.Enemy, rarity).Length == 0)
                    rarity++;

            string[] candidates = Candidates(input.Enemy, rarity);
            if (candidates.Length == 0)
                return null;

            int index = Mathf.Min(candidates.Length - 1, (int)(random.NextUnit() * candidates.Length));
            return generator.GenerateOrdinary(candidates[index], rarity, input.Level);
        }

        private string[] Candidates(EnemyClass enemy, ItemRarity rarity) =>
            ordinaryTemplates.TryGetValue((enemy, rarity), out var candidates)
                ? candidates : ordinaryTemplates[(EnemyClass.None, rarity)];

        ItemRarity RollRarity(float luck, float draw)
        {
            float bonus = Mathf.Max(0f, luck) * settings.luckRarityBonus;
            if (Passes(draw, settings.legendaryChance + bonus)) return ItemRarity.Legendary;
            if (Passes(draw, settings.epicChance + bonus)) return ItemRarity.Epic;
            if (Passes(draw, settings.rareChance + bonus)) return ItemRarity.Rare;
            if (Passes(draw, settings.uncommonChance + bonus)) return ItemRarity.Uncommon;
            return ItemRarity.Common;
        }

        static bool Passes(float draw, float chance) => chance >= 1f || draw < chance;

        internal RolledItem GenerateUnique(string templateId, int level, HeroClass hero = HeroClass.None)
        {
            ItemBaseAsset heroItem = HeroItems.FirstOrDefault(item => item.ItemId == templateId);
            if ((heroItem?.HeroSource ?? HeroClass.None) != hero)
                return null;
            if (string.IsNullOrEmpty(templateId) ||
                catalog.FindBase(templateId)?.Template?.TryGetTier(ItemRarity.Unique, out _) != true)
                return null;
            return generator.GenerateUnique(templateId, Mathf.Max(1, level));
        }

        internal static CombatItemDrops Create(RuntimeContentCatalog content)
        {
            if (content == null || content.items == null)
                return null;
            try
            {
                return new CombatItemDrops(content.items.CreateCatalog(),
                    content.itemDropSettings ?? new ItemDropSettings(), new SeededRandomSource(Guid.NewGuid().GetHashCode()),
                    content.items.BaseItems.Where(item => item != null && item.HeroSource == HeroClass.None &&
                            item.DropSource != EnemyClass.None)
                        .ToDictionary(item => item.ItemId, item => item.DropSource, StringComparer.Ordinal),
                    content.items.BaseItems.Where(item => item != null && item.HeroSource != HeroClass.None).ToArray());
            }
            catch (ArgumentException exception)
            {
                Debug.LogWarning($"Item drops could not be initialized. {exception.Message}", content.items);
                return null;
            }
        }
    }

    [Serializable]
    internal sealed class WaveRewardSave
    {
        public int consecutiveDryWaves;
        public RolledItem[] pending;
        public RolledItem[] earned;
        public string[] uniqueOccurrences;
        public HeroMilestoneProgress[] heroMilestones;
        public string restLevelKey;
        public RestDialogueContext restContext;
        public float restDelay;
        public WaveRewardQuality quality;
    }

    [Serializable]
    internal sealed class HeroMilestoneProgress
    {
        public string templateId;
        public double total;
        public long awarded;
    }
}
