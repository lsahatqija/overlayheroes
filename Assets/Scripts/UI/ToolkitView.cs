using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{
    internal static class ToolkitView
    {
        public static VisualElement Mount(MonoBehaviour owner, string resourceName, float sortingOrder = 0f)
        {
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                canvas.enabled = false;

            UIDocument document = owner.GetComponent<UIDocument>();
            if (document == null)
                document = owner.gameObject.AddComponent<UIDocument>();

            if (document.panelSettings == null)
                document.panelSettings = RuntimeAssets.Catalog?.panelSettings
                    ?? Resources.Load<PanelSettings>("UI Toolkit/OverlayPanelSettings");

            VisualTreeAsset tree = RuntimeAssets.Catalog?.GetUi(resourceName)
                ?? Resources.Load<VisualTreeAsset>($"UI Toolkit/{resourceName}");
            document.visualTreeAsset = tree;
            document.sortingOrder = sortingOrder;
            VisualElement root = document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.style.position = Position.Absolute;
            root.style.left = 0;
            root.style.top = 0;
            root.style.right = 0;
            root.style.bottom = 0;
            if (tree == null)
                Debug.LogError($"Missing UI Toolkit document: {resourceName}", owner);
            return root;
        }

        public static void SetVisible(VisualElement element, bool visible)
        {
            if (element != null)
                element.EnableInClassList("is-hidden", !visible);
        }

        public static void SetVisibility(VisualElement element, bool visible)
        {
            if (element != null)
                element.style.visibility = visible ? Visibility.Visible : Visibility.Hidden;
        }

        public static void SetOpen(VisualElement element, bool open)
        {
            if (element == null) return;
            element.EnableInClassList("is-open", open);
            element.pickingMode = open ? PickingMode.Position : PickingMode.Ignore;
        }

        public static void SetHierarchyPicking(VisualElement element, bool enabled)
        {
            if (element == null) return;
            element.pickingMode = enabled ? PickingMode.Position : PickingMode.Ignore;
            foreach (VisualElement child in element.Children())
                SetHierarchyPicking(child, enabled);
        }

        public static void SetDrawerOpen(VisualElement drawer, bool open)
        {
            SetOpen(drawer, open);
            drawer?.Query<Button>(className: "drawer-tab").ForEach(tab => tab.pickingMode = PickingMode.Position);
        }

        public static void PositionAtWorld(VisualElement element, Vector3 worldPosition, Vector2 pixelOffset)
        {
            if (element?.panel == null || Camera.main == null) return;
            Vector3 screen = Camera.main.WorldToScreenPoint(worldPosition);
            if (screen.z <= 0f)
            {
                element.style.display = DisplayStyle.None;
                return;
            }

            element.style.display = DisplayStyle.Flex;
            Vector2 panel = RuntimePanelUtils.ScreenToPanel(element.panel,
                new Vector2(screen.x + pixelOffset.x, Screen.height - screen.y - pixelOffset.y));
            element.style.left = panel.x;
            element.style.top = panel.y;
        }

        public static Vector3 ActorTop(Component actor)
        {
            Renderer renderer = actor == null ? null : actor.GetComponentInChildren<Renderer>();
            return renderer == null ? actor.transform.position : new Vector3(renderer.bounds.center.x, renderer.bounds.max.y, renderer.bounds.center.z);
        }

        public static void SetSprite(VisualElement element, Sprite sprite)
        {
            if (element != null)
                element.style.backgroundImage = sprite == null ? StyleKeyword.None : new StyleBackground(sprite);
        }

        public static void SetPercentFill(VisualElement fill, float normalizedValue)
        {
            if (fill != null)
                fill.style.width = Length.Percent(Mathf.Clamp01(normalizedValue) * 100f);
        }

        public static void SetVerticalPercentFill(VisualElement fill, float normalizedValue)
        {
            if (fill != null)
                fill.style.height = Length.Percent(Mathf.Clamp01(normalizedValue) * 100f);
        }
    }
}
