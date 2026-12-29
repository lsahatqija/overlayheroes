using System;
using System.Collections.Generic;
using OverlayHeroes.Loadouts;
using OverlayHeroes.Runtime;
using UnityEditor;
using UnityEngine;

namespace OverlayHeroes.EditorTools
{
    [CustomEditor(typeof(ItemBaseAsset))]
    internal sealed class ItemBaseAssetEditor : Editor
    {
        private readonly HashSet<ItemRarity> expanded = new HashSet<ItemRarity>();

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            ItemAuthoringGUI.Field(serializedObject, "itemId", "Stable Item ID");
            EditorGUILayout.HelpBox("Keep this ID after the item ships. Saved items and reward events reference it.", MessageType.Info);
            ItemAuthoringGUI.Field(serializedObject, "nameKey", "Name or Localization Key");
            ItemAuthoringGUI.Field(serializedObject, "essenceSaleValue", "Base Cost");
            ItemAuthoringGUI.Field(serializedObject, "levelScaling", "Level Scaling");
            ItemAuthoringGUI.Field(serializedObject, "excludeFromOrdinaryDrops", "Exclude from Ordinary Drops");
            ItemAuthoringGUI.Field(serializedObject, "dropSource", "Drop Source (None = Any Enemy)");
            ItemAuthoringGUI.Field(serializedObject, "heroSource", "Associated Hero (None = Not a Hero Item)");
            if (serializedObject.FindProperty("heroSource").intValue != (int)HeroClass.None)
            {
                ItemAuthoringGUI.Field(serializedObject, "heroMilestoneMetric", "Milestone Metric");
                ItemAuthoringGUI.Field(serializedObject, "heroMilestoneInterval", "Milestone Interval");
            }
            ItemAuthoringGUI.Errors(ItemAuthoringValidation.General(serializedObject));

            EditorGUILayout.Space();
            DrawIcons();
            ItemAuthoringGUI.Errors(ItemAuthoringValidation.Icons(serializedObject));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Rarity Tiers", EditorStyles.boldLabel);
            var tiers = serializedObject.FindProperty("rarityTiers");
            foreach (ItemRarity rarity in Enum.GetValues(typeof(ItemRarity)))
                DrawTier(tiers, rarity);

            var layoutIssues = new List<string>(ItemAuthoringValidation.TierLayout(tiers));
            ItemAuthoringGUI.Errors(layoutIssues);
            if (layoutIssues.Count > 0)
                EditorGUILayout.PropertyField(tiers, new GUIContent("Repair Rarity Entries"), true);

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawIcons()
        {
            EditorGUILayout.LabelField("Icon Pool", EditorStyles.boldLabel);
            var icons = serializedObject.FindProperty("icons");
            for (int i = 0; i < icons.arraySize; i++)
            {
                var icon = icons.GetArrayElementAtIndex(i);
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.PropertyField(icon.FindPropertyRelative("id"), new GUIContent("Stable Icon ID"));
                    var sprite = icon.FindPropertyRelative("sprite");
                    EditorGUILayout.PropertyField(sprite);
                    if (sprite.objectReferenceValue is Sprite preview)
                    {
                        var thumbnail = AssetPreview.GetAssetPreview(preview) ?? AssetPreview.GetMiniThumbnail(preview);
                        if (AssetPreview.IsLoadingAssetPreview(preview.GetInstanceID()))
                            Repaint();
                        if (thumbnail != null)
                            GUILayout.Label(thumbnail, GUILayout.Width(48), GUILayout.Height(48));
                    }
                    if (GUILayout.Button($"Remove Icon {i + 1}", EditorStyles.miniButton))
                    {
                        icons.DeleteArrayElementAtIndex(i);
                        break;
                    }
                }
            }
            if (GUILayout.Button("Add Icon"))
            {
                int index = icons.arraySize;
                icons.InsertArrayElementAtIndex(index);
                var entry = icons.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("id").stringValue = "";
                entry.FindPropertyRelative("sprite").objectReferenceValue = null;
            }
        }

        private void DrawTier(SerializedProperty tiers, ItemRarity rarity)
        {
            SerializedProperty tier = FindTier(tiers, rarity);
            var disabled = tier?.FindPropertyRelative("disabled");
            bool enabled = disabled != null && !disabled.boolValue;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (EditorGUILayout.Foldout(expanded.Contains(rarity), rarity.ToString(), true))
                    expanded.Add(rarity);
                else
                    expanded.Remove(rarity);

                bool nextEnabled = EditorGUILayout.ToggleLeft("Enabled", enabled, GUILayout.Width(80));
                if (nextEnabled != enabled)
                {
                    if (tier == null)
                    {
                        tier = AddTier(tiers, rarity);
                        expanded.Add(rarity);
                    }
                    tier.FindPropertyRelative("disabled").boolValue = !nextEnabled;
                    enabled = nextEnabled;
                }
            }
            if (tier == null || !expanded.Contains(rarity))
            {
                if (enabled)
                    ItemAuthoringGUI.Errors(ItemAuthoringValidation.Tier(tier));
                return;
            }

            using (new EditorGUI.IndentLevelScope())
            using (new EditorGUI.DisabledScope(!enabled))
            {
                EditorGUILayout.PropertyField(tier.FindPropertyRelative("rankModifier"));
                EditorGUILayout.PropertyField(tier.FindPropertyRelative("saleMultiplier"));
                EditorGUILayout.PropertyField(tier.FindPropertyRelative("distinctPositives"));
                EditorGUILayout.PropertyField(tier.FindPropertyRelative("skipNegativeChance"));
                EditorGUILayout.PropertyField(tier.FindPropertyRelative("bonusPositiveWithNegative"));
                DrawPool(tier, "positive", "Positive");
                DrawPool(tier, "negative", "Negative");
            }
            if (enabled)
                ItemAuthoringGUI.Errors(ItemAuthoringValidation.Tier(tier));
        }

        private static void DrawPool(SerializedProperty tier, string prefix, string label)
        {
            EditorGUILayout.PropertyField(tier.FindPropertyRelative(prefix + "Count"), new GUIContent(label + " Roll Count"));
            var pool = tier.FindPropertyRelative(prefix + "Effects");
            pool.isExpanded = EditorGUILayout.Foldout(pool.isExpanded, $"{label} Affix Pool ({pool.arraySize})", true);
            if (!pool.isExpanded) return;

            using (new EditorGUI.IndentLevelScope())
            {
                for (int i = 0; i < pool.arraySize; i++)
                {
                    var entry = pool.GetArrayElementAtIndex(i);
                    var affix = entry.FindPropertyRelative("affix");
                    EditorGUILayout.PropertyField(affix, new GUIContent($"Affix {i + 1}"));
                    EditorGUILayout.PropertyField(entry.FindPropertyRelative("weight"), new GUIContent("Relative Weight"));
                    if (GUILayout.Button($"Remove Affix {i + 1}", EditorStyles.miniButton))
                    {
                        pool.DeleteArrayElementAtIndex(i);
                        break;
                    }
                }
                if (GUILayout.Button($"Add {label} Affix"))
                {
                    int index = pool.arraySize;
                    pool.InsertArrayElementAtIndex(index);
                    var entry = pool.GetArrayElementAtIndex(index);
                    entry.FindPropertyRelative("affix").objectReferenceValue = null;
                    entry.FindPropertyRelative("weight").floatValue = 1;
                }
            }
        }

        private static SerializedProperty FindTier(SerializedProperty tiers, ItemRarity rarity)
        {
            for (int i = 0; i < tiers.arraySize; i++)
            {
                var tier = tiers.GetArrayElementAtIndex(i);
                if (tier.FindPropertyRelative("rarity").intValue == (int)rarity)
                    return tier;
            }
            return null;
        }

        private static SerializedProperty AddTier(SerializedProperty tiers, ItemRarity rarity)
        {
            int index = tiers.arraySize;
            tiers.InsertArrayElementAtIndex(index);
            var tier = tiers.GetArrayElementAtIndex(index);
            tier.FindPropertyRelative("rarity").intValue = (int)rarity;
            tier.FindPropertyRelative("rankModifier").floatValue = 1;
            tier.FindPropertyRelative("saleMultiplier").floatValue = 1;
            tier.FindPropertyRelative("positiveCount").intValue = 0;
            tier.FindPropertyRelative("negativeCount").intValue = 0;
            tier.FindPropertyRelative("distinctPositives").boolValue = false;
            tier.FindPropertyRelative("skipNegativeChance").floatValue = 0;
            tier.FindPropertyRelative("bonusPositiveWithNegative").boolValue = false;
            tier.FindPropertyRelative("positiveEffects").ClearArray();
            tier.FindPropertyRelative("negativeEffects").ClearArray();
            return tier;
        }
    }

    [CustomEditor(typeof(ItemAffixAsset))]
    internal sealed class ItemAffixAssetEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("Keep the affix ID stable. Repeated rolls with the same ID stack into one effect.", MessageType.Info);
            ItemAuthoringGUI.Errors(ItemAuthoringValidation.Validate((ItemAffixAsset)target));
        }
    }

    [CustomEditor(typeof(ItemCatalogAsset))]
    internal sealed class ItemCatalogAssetEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("Add templates to Base Items to make them available to this catalog. Assign affixes directly in a template's pools.", MessageType.Info);
            ItemAuthoringGUI.Errors(ItemAuthoringValidation.Validate((ItemCatalogAsset)target));
        }
    }

    internal static class ItemAuthoringGUI
    {
        internal static void Field(SerializedObject source, string name, string label) =>
            EditorGUILayout.PropertyField(source.FindProperty(name), new GUIContent(label), true);

        internal static void Errors(IEnumerable<string> issues)
        {
            foreach (string issue in issues)
                EditorGUILayout.HelpBox(issue, MessageType.Error);
        }
    }
}
