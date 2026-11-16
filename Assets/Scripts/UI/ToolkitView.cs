using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{
    internal static class ToolkitView
    {
        public static VisualElement Mount(MonoBehaviour owner, string resourceName)
        {
            foreach (Canvas canvas in owner.GetComponentsInChildren<Canvas>(true))
                canvas.enabled = false;

            UIDocument document = owner.GetComponent<UIDocument>();
            if (document == null)
                document = owner.gameObject.AddComponent<UIDocument>();

            if (document.panelSettings == null)
                document.panelSettings = Resources.Load<PanelSettings>("UI Toolkit/OverlayPanelSettings");

            VisualTreeAsset tree = Resources.Load<VisualTreeAsset>($"UI Toolkit/{resourceName}");
            document.visualTreeAsset = tree;
            VisualElement root = document.rootVisualElement;
            if (tree == null)
                Debug.LogError($"Missing UI Toolkit document: {resourceName}", owner);
            return root;
        }

        public static void SetVisible(VisualElement element, bool visible)
        {
            if (element != null)
                element.EnableInClassList("is-hidden", !visible);
        }

        public static void SetSprite(VisualElement element, Sprite sprite)
        {
            if (element != null)
                element.style.backgroundImage = sprite == null ? StyleKeyword.None : new StyleBackground(sprite);
        }
    }
}
