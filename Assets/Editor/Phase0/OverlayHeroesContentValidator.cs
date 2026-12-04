using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using OverlayHeroes.Runtime;

namespace OverlayHeroes.Phase0
{
    public enum ValidationSeverity
    {
        Warning,
        Error
    }

    public sealed class ValidationIssue
    {
        public ValidationIssue(ValidationSeverity severity, string assetPath, string message)
        {
            Severity = severity;
            AssetPath = assetPath;
            Message = message;
        }

        public ValidationSeverity Severity { get; }
        public string AssetPath { get; }
        public string Message { get; }

        public override string ToString()
        {
            return $"[{Severity}] {AssetPath}: {Message}";
        }
    }

    /// <summary>
    /// Non-destructive checks for the legacy content assumptions that the refactor must preserve.
    /// This deliberately uses serialized property names instead of runtime types so it remains
    /// independent from Assembly-CSharp until Phase 1 introduces proper assembly boundaries.
    /// </summary>
    public static class OverlayHeroesContentValidator
    {
        private const string MainScenePath = "Assets/Resources/Art/Scenes/SampleScene.unity";

        [MenuItem("Overlay Heroes/Validation/Run Phase 0 Content Validation")]
        public static void RunFromMenu()
        {
            IReadOnlyList<ValidationIssue> issues = ValidateAll();
            foreach (ValidationIssue issue in issues)
            {
                if (issue.Severity == ValidationSeverity.Error)
                    Debug.LogError(issue.ToString());
                else
                    Debug.LogWarning(issue.ToString());
            }

            int errors = issues.Count(issue => issue.Severity == ValidationSeverity.Error);
            int warnings = issues.Count - errors;
            Debug.Log($"Phase 0 content validation complete: {errors} error(s), {warnings} warning(s).");
        }

        public static IReadOnlyList<ValidationIssue> ValidateAll()
        {
            var issues = new List<ValidationIssue>();
            ValidateBuildScenes(issues);
            ValidateZonesAndLevels(issues);
            RuntimeContentCatalog catalog = RuntimeAssets.Catalog;
            EncounterContent.TryPrepare(catalog?.zones, int.MaxValue, (asset, error, message) =>
                issues.Add(new ValidationIssue(error ? ValidationSeverity.Error : ValidationSeverity.Warning,
                    asset != null ? AssetDatabase.GetAssetPath(asset) : "Resources/RuntimeContentCatalog", message)), out _);
            ValidateAuthoredContentExists(issues);
            ValidateHeroClasses(issues);
            ValidateAuthoredAbilities(issues);
            ValidateActorAnimationStates(issues);
            ValidateResourceLoads(issues);
            ValidateMissingScripts(issues);
            return issues;
        }

        private static void ValidateBuildScenes(ICollection<ValidationIssue> issues)
        {
            EditorBuildSettingsScene[] enabled = EditorBuildSettings.scenes.Where(scene => scene.enabled).ToArray();
            if (enabled.Length != 1)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "ProjectSettings/EditorBuildSettings.asset",
                    $"Expected exactly one enabled baseline scene, found {enabled.Length}."));
            }

            if (!enabled.Any(scene => scene.path == MainScenePath))
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    MainScenePath,
                    "The baseline scene is not enabled in Build Settings."));
            }
        }

        private static void ValidateZonesAndLevels(ICollection<ValidationIssue> issues)
        {
            string[] zoneGuids = AssetDatabase.FindAssets("t:ZoneSO", new[] { "Assets/Resources/Levels" });
            if (zoneGuids.Length == 0)
            {
                issues.Add(new ValidationIssue(ValidationSeverity.Error, "Assets/Resources/Levels", "No ZoneSO assets were found."));
                return;
            }

            var orders = new Dictionary<int, string>();
            foreach (string guid in zoneGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var zone = AssetDatabase.LoadAssetAtPath<ZoneSO>(path);
                if (zone == null || zone.Testing)
                    continue;
                if (zone.levels != null && zone.levels.Count > 0 &&
                    zone.levels.All(level => level != null && level.Testing))
                    continue;

                var serializedZone = new SerializedObject(zone);
                SerializedProperty order = serializedZone.FindProperty("ZoneOrder");
                SerializedProperty levels = serializedZone.FindProperty("levels");

                if (order != null)
                {
                    if (orders.TryGetValue(order.intValue, out string existingPath))
                    {
                        issues.Add(new ValidationIssue(
                            ValidationSeverity.Warning,
                            path,
                            $"ZoneOrder {order.intValue} is also used by {existingPath}; Resources ordering may be ambiguous."));
                    }
                    else
                    {
                        orders.Add(order.intValue, path);
                    }
                }

                if (levels == null || !levels.isArray || levels.arraySize == 0)
                {
                    issues.Add(new ValidationIssue(ValidationSeverity.Error, path, "Zone contains no levels."));
                    continue;
                }

                for (int i = 0; i < levels.arraySize; i++)
                {
                    UnityEngine.Object level = levels.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (level == null)
                    {
                        issues.Add(new ValidationIssue(ValidationSeverity.Error, path, $"Level reference at index {i} is missing."));
                        continue;
                    }

                    if (level is LevelSO { Testing: false })
                        ValidateLevel(level, issues);
                }
            }
        }

        private static void ValidateLevel(UnityEngine.Object level, ICollection<ValidationIssue> issues)
        {
            string path = AssetDatabase.GetAssetPath(level);
            var serializedLevel = new SerializedObject(level);
            SerializedProperty waves = serializedLevel.FindProperty("Waves");
            SerializedProperty preBossWaveCount = serializedLevel.FindProperty("preBossWaveCount");
            SerializedProperty bossWave = serializedLevel.FindProperty("bossWave");

            if (waves == null || !waves.isArray || waves.arraySize == 0)
                issues.Add(new ValidationIssue(ValidationSeverity.Error, path, "Level contains no authored waves."));
            else
            {
                for (int i = 0; i < waves.arraySize; i++)
                {
                    SerializedProperty wave = waves.GetArrayElementAtIndex(i);
                    SerializedProperty enemies = wave.FindPropertyRelative("m_Enemies");
                    if (enemies == null || !enemies.isArray || enemies.arraySize == 0)
                        issues.Add(new ValidationIssue(ValidationSeverity.Warning, path, $"Wave {i} contains no enemies."));
                }
            }

            if (preBossWaveCount == null || preBossWaveCount.intValue < 1)
                issues.Add(new ValidationIssue(ValidationSeverity.Error, path, "preBossWaveCount must be at least one."));

            if (bossWave == null)
                issues.Add(new ValidationIssue(ValidationSeverity.Error, path, "bossWave is missing."));
            else
            {
                SerializedProperty bossEnemies = bossWave.FindPropertyRelative("m_Enemies");
                if (bossEnemies == null || !bossEnemies.isArray || bossEnemies.arraySize == 0)
                    issues.Add(new ValidationIssue(ValidationSeverity.Warning, path, "Boss wave contains no enemies."));
            }
        }

        private static void ValidateAuthoredContentExists(ICollection<ValidationIssue> issues)
        {
            RequireAssets("t:HeroData", "Assets/Resources", "hero definitions", issues);
            RequireAssets("t:EnemyData", "Assets/Resources", "enemy definitions", issues);
            RequireAssets("t:Ability", "Assets/Resources/Abilities", "ability definitions", issues);
        }

        private static void ValidateHeroClasses(ICollection<ValidationIssue> issues)
        {
            var classes = new Dictionary<int, string>();
            foreach (string guid in AssetDatabase.FindAssets("t:HeroData", new[] { "Assets/Resources" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(path);
                if (asset == null) continue;
                SerializedProperty heroClass = new SerializedObject(asset).FindProperty("HeroClass");
                if (heroClass == null) continue;
                if (classes.TryGetValue(heroClass.intValue, out string existing))
                    issues.Add(new ValidationIssue(ValidationSeverity.Warning, path,
                        $"HeroClass {heroClass.intValue} is also used by {existing}; party lookup may be ambiguous."));
                else
                    classes.Add(heroClass.intValue, path);
            }
        }

        private static void ValidateAuthoredAbilities(ICollection<ValidationIssue> issues)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Ability", new[] { "Assets/Resources/Abilities" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Ability ability = AssetDatabase.LoadAssetAtPath<Ability>(path);
                if (ability == null)
                    continue;
                foreach (string error in ability.ValidateAuthoredDefinition())
                    issues.Add(new ValidationIssue(ValidationSeverity.Error, path, error));
            }
        }

        private static void ValidateActorAnimationStates(ICollection<ValidationIssue> issues)
        {
            var checkedControllers = new HashSet<RuntimeAnimatorController>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || !prefab.TryGetComponent(out ActorPresentation presentation))
                    continue;

                Animator animator = presentation.AnimationDriver;
                RuntimeAnimatorController controller = animator != null ? animator.runtimeAnimatorController : null;
                while (controller is AnimatorOverrideController overrides)
                    controller = overrides.runtimeAnimatorController;
                if (controller is not AnimatorController authored || !checkedControllers.Add(controller))
                    continue;

                AnimatorControllerLayer[] layers = authored.layers;
                foreach (AbilityAnimation slot in Enum.GetValues(typeof(AbilityAnimation)))
                {
                    if (layers.Length > 0 && layers[0].name == "Base Layer" &&
                        layers[0].stateMachine.states.Any(state => state.state != null && state.state.name == slot.ToString()))
                        continue;

                    issues.Add(new ValidationIssue(ValidationSeverity.Error, AssetDatabase.GetAssetPath(authored),
                        $"Missing ability animation state 'Base Layer.{slot}'."));
                }
            }
        }

        private static void ValidateResourceLoads(ICollection<ValidationIssue> issues)
        {
            RequireResource("Prefabs/DamageNumber", "GameObject", issues);
            RequireResource("Settings/GameSettings", "GameSettingsSO", issues);
            RequireResource("Settings/VisualFXSettings", "VisualFXSettingsSO", issues);
            RequireAssets("t:ZoneSO", "Assets/Resources/Levels/Zones", "loadable zones", issues);
            RequireAssets("t:Prefab", "Assets/Resources/Prefabs/Heroes/FinalHeroes", "recruitable hero prefabs", issues);
        }

        private static void RequireResource(string resourcePath, string expectedType, ICollection<ValidationIssue> issues)
        {
            UnityEngine.Object[] matches = Resources.LoadAll(resourcePath);
            int matching = matches.Count(asset => asset != null && asset.GetType().Name == expectedType);
            if (matching != 1)
                issues.Add(new ValidationIssue(ValidationSeverity.Error, "Resources/" + resourcePath,
                    $"Expected one {expectedType} at this Resources path, found {matching}."));
        }

        private static void RequireAssets(
            string filter,
            string root,
            string description,
            ICollection<ValidationIssue> issues)
        {
            if (AssetDatabase.FindAssets(filter, new[] { root }).Length == 0)
                issues.Add(new ValidationIssue(ValidationSeverity.Error, root, $"No {description} were found."));
        }

        private static void ValidateMissingScripts(ICollection<ValidationIssue> issues)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                    continue;

                int missing = prefab.GetComponentsInChildren<Transform>(true)
                    .Sum(transform => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject));
                if (missing > 0)
                    issues.Add(new ValidationIssue(ValidationSeverity.Error, path, $"Prefab contains {missing} missing script reference(s)."));
            }
        }
    }
}
