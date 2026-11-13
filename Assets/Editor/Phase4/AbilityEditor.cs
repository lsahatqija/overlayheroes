using UnityEditor;
using OverlayHeroes.Runtime;

namespace OverlayHeroes.EditorTools
{
    [CustomEditor(typeof(Ability), true)]
    public sealed class AbilityEditor : UnityEditor.Editor
    {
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
            EditorGUILayout.Space();
            Draw("targeting");
            Draw("conditions");
            Draw("cost");
            Draw("cooldownDefinition");
            EditorGUILayout.Space();
            Draw("damage");
            Draw("healing");
            Draw("staminaEffect");
            Draw("status");
            Draw("vfx");
            serializedObject.ApplyModifiedProperties();
        }

        private void Draw(string propertyName) =>
            EditorGUILayout.PropertyField(serializedObject.FindProperty(propertyName), true);
    }
}
