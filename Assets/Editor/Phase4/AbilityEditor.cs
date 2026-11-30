using UnityEditor;
using OverlayHeroes.Runtime;

namespace OverlayHeroes.EditorTools
{
    [CustomEditor(typeof(Ability), true)]
    public sealed class AbilityEditor : UnityEditor.Editor
    {
        private static readonly string[] PositionProperties = { "position1", "position2", "position3", "position4" };
        private static readonly UnityEngine.GUIContent[] PositionLabels =
        {
            new UnityEngine.GUIContent("Nearest"),
            new UnityEngine.GUIContent("Near-Mid"),
            new UnityEngine.GUIContent("Far-Mid"),
            new UnityEngine.GUIContent("Farthest")
        };

        public override void OnInspectorGUI()
        {
            if (target.GetType() != typeof(Ability))
            {
                DrawDefaultInspector();
                return;
            }

            serializedObject.Update();
            Draw("abilityName");
            Draw("icon");
            Draw("animationName");
            Draw("power");
            Draw("scalingAttribute");
            Draw("scalingFactor");
            EditorGUILayout.Space();
            DrawTargeting();
            Draw("conditions");
            Draw("cost");
            Draw("cooldownDefinition");
            EditorGUILayout.Space();
            Draw("damage");
            Draw("healing");
            Draw("staminaEffect");
            Draw("status");
            Draw("casterRestoration");
            Draw("vfx");
            serializedObject.ApplyModifiedProperties();
        }

        private void Draw(string propertyName) =>
            EditorGUILayout.PropertyField(serializedObject.FindProperty(propertyName), true);

        private void DrawTargeting()
        {
            SerializedProperty targeting = serializedObject.FindProperty("targeting");
            EditorGUILayout.LabelField("Targeting", EditorStyles.boldLabel);
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(targeting.FindPropertyRelative("side"));
            EditorGUILayout.LabelField("Target Positions");
            DrawPositionToggles(targeting);
            EditorGUILayout.PropertyField(targeting.FindPropertyRelative("statePreference"),
                new UnityEngine.GUIContent("State Preference"));
            DrawRelative(targeting, "maximumTargets");
            DrawRelative(targeting, "affectedNeighbors");
            DrawRelative(targeting, "piercing");
            DrawRelative(targeting, "requireAlive");
            DrawRelative(targeting, "requireTargetable");
            DrawRelative(targeting, "excludeOwner");
            DrawRelative(targeting, "minimumHealthPercent");
            DrawRelative(targeting, "maximumHealthPercent");
            EditorGUI.indentLevel--;
        }

        private static void DrawPositionToggles(SerializedProperty targeting)
        {
            float requiredWidth = 0f;
            for (int i = 0; i < PositionLabels.Length; i++)
                requiredWidth += UnityEngine.GUI.skin.toggle.CalcSize(PositionLabels[i]).x + 4f;
            bool horizontal = requiredWidth <= EditorGUIUtility.currentViewWidth - 45f;
            if (horizontal) EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < PositionProperties.Length; i++)
            {
                SerializedProperty property = targeting.FindPropertyRelative(PositionProperties[i]);
                float width = UnityEngine.GUI.skin.toggle.CalcSize(PositionLabels[i]).x + 4f;
                property.boolValue = UnityEngine.GUILayout.Toggle(property.boolValue, PositionLabels[i],
                    UnityEngine.GUILayout.Width(width));
            }
            if (horizontal) EditorGUILayout.EndHorizontal();
        }

        private static void DrawRelative(SerializedProperty parent, string propertyName) =>
            EditorGUILayout.PropertyField(parent.FindPropertyRelative(propertyName));
    }
}
