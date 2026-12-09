using System;
using OverlayHeroes.Runtime;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace OverlayHeroes.EditorTools
{
    [CustomEditor(typeof(HeroData))]
    internal sealed class HeroDataEditor : ActorDataEditor
    {
        protected override string StartingProperty => nameof(HeroData.heroAttributes);
    }

    [CustomEditor(typeof(EnemyData))]
    internal sealed class EnemyDataEditor : ActorDataEditor
    {
        protected override string StartingProperty => nameof(EnemyData.enemyAttributes);
    }

    internal abstract class ActorDataEditor : UnityEditor.Editor
    {
        private const string IdealProperty = nameof(HeroData.idealAllocation);
        protected abstract string StartingProperty { get; }

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            var readout = new TextField("Allocation Summary") { isReadOnly = true, multiline = true };
            readout.AddToClassList("unity-base-field__aligned");
            var idealField = root.Query<PropertyField>().Where(field => field.bindingPath == IdealProperty).First();
            if (idealField == null)
                root.Add(readout);
            else
                idealField.parent.Insert(idealField.parent.IndexOf(idealField) + 1, readout);

            UpdateSummary(serializedObject, readout);
            readout.TrackSerializedObjectValue(serializedObject, source => UpdateSummary(source, readout));
            return root;
        }

        private void UpdateSummary(SerializedObject source, TextField readout)
        {
            var starting = source.FindProperty(StartingProperty);
            var ideal = source.FindProperty(IdealProperty);
            long idealTotal = 0;
            long startingTotal = 0;
            foreach (AttributeList attribute in Enum.GetValues(typeof(AttributeList)))
            {
                if (attribute == AttributeList.None)
                    continue;
                string name = attribute.ToString();
                startingTotal += starting.FindPropertyRelative(name).intValue;
                idealTotal += ideal.FindPropertyRelative(name).intValue;
            }

            long allocated = idealTotal - startingTotal;
            long remaining = Constants.IdealAllocationPoints - allocated;
            string progress = remaining switch
            {
                > 0 => $"{remaining} remaining",
                < 0 => $"{-remaining} over budget",
                _ => "Complete"
            };
            readout.SetValueWithoutNotify($"Ideal total {idealTotal}\nAllocated {allocated} / {Constants.IdealAllocationPoints} · {progress}");
        }
    }
}
