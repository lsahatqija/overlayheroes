using UnityEditor;
using UnityEngine;
using OverlayHeroes.Runtime;

namespace OverlayHeroes.EditorTools
{
    public static class AbilityTemplateCreator
    {
        private const string Folder = "Assets/Resources/Abilities/Templates";
        private const string Path = Folder + "/Basic Damage Ability.asset";

        [MenuItem("Overlay Heroes/Abilities/Create Basic Damage Template")]
        public static string Create()
        {
            Ability existing = AssetDatabase.LoadAssetAtPath<Ability>(Path);
            if (existing != null)
                return Path;

            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Resources/Abilities", "Templates");

            Ability ability = ScriptableObject.CreateInstance<Ability>();
            ability.abilityName = "Basic Damage Ability";
            ability.targeting.side = AbilityTargetSide.Enemies;
            ability.targeting.position1 = true;
            ability.targeting.statePreference = AbilityTargetStatePreference.None;
            ability.targeting.maximumTargets = 1;
            ability.cost.stamina = 10f;
            ability.cooldownDefinition.seconds = 5f;
            ability.damage.enabled = true;
            ability.damage.amount = 10f;
            ability.healing.enabled = false;
            ability.status.enabled = false;

            var serialized = new SerializedObject(ability);
            serialized.FindProperty("useAuthoredPipeline").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(ability, Path);
            AssetDatabase.SaveAssets();
            return Path;
        }
    }
}
