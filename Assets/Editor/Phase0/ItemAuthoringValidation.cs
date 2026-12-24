using System;
using System.Collections.Generic;
using OverlayHeroes.Loadouts;
using OverlayHeroes.Runtime;
using UnityEditor;
using UnityEngine;

namespace OverlayHeroes.EditorTools
{
    public static class ItemAuthoringValidation
    {
        public static IReadOnlyList<string> Validate(ItemBaseAsset asset)
        {
            using var source = new SerializedObject(asset);
            var issues = new List<string>(General(source));
            issues.AddRange(Icons(source));
            issues.AddRange(TierLayout(source.FindProperty("rarityTiers")));
            foreach (SerializedProperty tier in source.FindProperty("rarityTiers"))
            {
                if (!tier.FindPropertyRelative("disabled").boolValue)
                    issues.AddRange(Tier(tier));
            }
            if (issues.Count == 0)
                Check(() => asset.CreateDefinition(), issues);
            return issues;
        }

        public static IReadOnlyList<string> Validate(ItemAffixAsset asset)
        {
            var issues = new List<string>();
            Check(() => asset.CreateRoll(1), issues);
            return issues;
        }

        public static IReadOnlyList<string> Validate(ItemCatalogAsset asset)
        {
            var issues = new List<string>();
            if (asset.BaseItems.Count == 0)
                issues.Add("Add at least one base item.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ItemBaseAsset item in asset.BaseItems)
            {
                if (item == null)
                {
                    issues.Add("Base Items contains a missing template.");
                    continue;
                }
                if (!string.IsNullOrWhiteSpace(item.ItemId) && !ids.Add(item.ItemId))
                    issues.Add($"Duplicate item ID '{item.ItemId}'.");
                foreach (string issue in Validate(item))
                    issues.Add($"{item.name}: {issue}");
            }
            ValidateAffixes(asset.Prefixes, ItemAffixKind.Prefix, issues);
            ValidateAffixes(asset.Suffixes, ItemAffixKind.Suffix, issues);
            return issues;
        }

        private static void ValidateAffixes(IReadOnlyList<ItemAffixAsset> assets, ItemAffixKind kind, List<string> issues)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ItemAffixAsset affix in assets)
            {
                if (affix == null)
                {
                    issues.Add($"{kind} list contains a missing affix.");
                    continue;
                }
                if (affix.Kind != kind)
                    issues.Add($"{affix.name} is listed as {kind} but is authored as {affix.Kind}.");
                if (!string.IsNullOrWhiteSpace(affix.AffixId) && !ids.Add(affix.AffixId))
                    issues.Add($"Duplicate {kind} affix ID '{affix.AffixId}'.");
                foreach (string issue in Validate(affix))
                    issues.Add($"{affix.name}: {issue}");
            }
        }

        internal static IEnumerable<string> General(SerializedObject source)
        {
            if (string.IsNullOrWhiteSpace(source.FindProperty("itemId").stringValue))
                yield return "Enter a stable item ID.";
            if (string.IsNullOrWhiteSpace(source.FindProperty("nameKey").stringValue))
                yield return "Enter a name or localization key.";
            if (source.FindProperty("essenceSaleValue").intValue < 0)
                yield return "Base cost must be zero or greater.";
            if (!Positive(source.FindProperty("levelScaling").floatValue))
                yield return "Level scaling must be finite and greater than zero.";
        }

        internal static IEnumerable<string> Icons(SerializedObject source)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal)
            {
                source.FindProperty("itemId").stringValue
            };
            var icons = source.FindProperty("icons");
            if (icons.arraySize == 0 && source.FindProperty("sprite").objectReferenceValue == null)
            {
                foreach (SerializedProperty tier in source.FindProperty("rarityTiers"))
                {
                    if (tier.FindPropertyRelative("disabled").boolValue) continue;
                    yield return "An enabled tier requires at least one icon or a legacy sprite.";
                    break;
                }
            }
            for (int i = 0; i < icons.arraySize; i++)
            {
                var icon = icons.GetArrayElementAtIndex(i);
                string id = icon.FindPropertyRelative("id").stringValue;
                if (string.IsNullOrWhiteSpace(id))
                    yield return $"Icon {i + 1} needs an ID.";
                else if (!ids.Add(id))
                    yield return $"Icon {i + 1} uses a duplicate or reserved ID '{id}'.";
                if (icon.FindPropertyRelative("sprite").objectReferenceValue == null)
                    yield return $"Icon {i + 1} needs a sprite.";
            }
        }

        internal static IEnumerable<string> TierLayout(SerializedProperty tiers)
        {
            var seen = new HashSet<ItemRarity>();
            for (int i = 0; i < tiers.arraySize; i++)
            {
                var rarity = (ItemRarity)tiers.GetArrayElementAtIndex(i).FindPropertyRelative("rarity").intValue;
                if (!Enum.IsDefined(typeof(ItemRarity), rarity) || !seen.Add(rarity))
                    yield return $"Tier entry {i + 1} has a duplicate or unknown rarity ({rarity}).";
            }
        }

        internal static IEnumerable<string> Tier(SerializedProperty tier)
        {
            var issues = new List<string>();
            var rarity = (ItemRarity)tier.FindPropertyRelative("rarity").intValue;
            if (!Positive(tier.FindPropertyRelative("rankModifier").floatValue))
                issues.Add("Rank modifier must be finite and greater than zero.");
            float sale = tier.FindPropertyRelative("saleMultiplier").floatValue;
            if (!(sale >= 0) || float.IsInfinity(sale))
                issues.Add("Sale multiplier must be finite and zero or greater.");
            var affixes = new Dictionary<string, ItemAffixAsset>(StringComparer.Ordinal);
            ItemEffectPool positive = Pool(tier, "positive", affixes, issues);
            ItemEffectPool negative = Pool(tier, "negative", affixes, issues);
            if (issues.Count == 0)
                Check(() => new ItemTierDefinition(rarity, positive, negative, sale,
                    tier.FindPropertyRelative("rankModifier").floatValue), issues);
            foreach (string issue in issues)
                yield return $"{rarity}: {issue}";
        }

        private static ItemEffectPool Pool(SerializedProperty tier, string side,
            Dictionary<string, ItemAffixAsset> affixes, List<string> issues)
        {
            int count = tier.FindPropertyRelative(side + "Count").intValue;
            var entries = tier.FindPropertyRelative(side + "Effects");
            var rolls = new List<ItemEffectRoll>();
            if (count < 0)
                issues.Add($"The {side} count cannot be negative.");
            for (int i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                var affix = entry.FindPropertyRelative("affix").objectReferenceValue as ItemAffixAsset;
                string label = $"{side} pool entry {i + 1}";
                float weight = entry.FindPropertyRelative("weight").floatValue;
                if (!Positive(weight))
                    issues.Add($"Weight for {label} must be finite and greater than zero.");
                if (affix == null)
                {
                    issues.Add($"Assign an affix to {label}.");
                    continue;
                }
                if (!string.IsNullOrWhiteSpace(affix.AffixId))
                {
                    if (affixes.TryGetValue(affix.AffixId, out var other) && other != affix)
                        issues.Add($"Different affix assets use ID '{affix.AffixId}'.");
                    else
                        affixes[affix.AffixId] = affix;
                }
                Check(() =>
                {
                    var roll = affix.CreateRoll(1);
                    if (Positive(weight))
                        rolls.Add(new ItemEffectRoll(roll.Kind, roll.Effect, weight));
                }, issues, $"{affix.name} in {label}: ");
            }
            if (count > 0 && rolls.Count == 0)
                issues.Add($"A nonzero {side} count needs at least one valid affix.");
            return count < 0 || (count > 0 && rolls.Count == 0) ? null : new ItemEffectPool(count, rolls);
        }

        private static bool Positive(float value) => value > 0 && !float.IsInfinity(value);

        private static void Check(Action action, List<string> issues, string prefix = "")
        {
            try { action(); }
            catch (ArgumentException ex) { issues.Add(prefix + ex.Message); }
        }
    }
}
