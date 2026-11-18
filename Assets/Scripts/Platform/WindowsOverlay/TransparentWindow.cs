using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Platform.WindowsOverlay
{
    public sealed class TransparentWindow : MonoBehaviour
    {
        IOverlayWindowAdapter adapter;
        bool lastClickThrough;

        void Awake()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            adapter = new WindowsOverlayWindowAdapter();
#else
            adapter = new NullOverlayWindowAdapter();
#endif
            adapter.Initialize();
            Application.runInBackground = true;
        }

        void Start() => UpdateClickThrough();

        void Update() => UpdateClickThrough();

        void UpdateClickThrough()
        {
            if (adapter == null) return;
            bool clickThrough = !PointerHitsToolkitUi();
            if (clickThrough == lastClickThrough) return;
            lastClickThrough = clickThrough;
            adapter.SetClickThrough(clickThrough);
        }

        static bool PointerHitsToolkitUi()
        {
            Vector2 screen = Input.mousePosition;
            foreach (UIDocument document in FindObjectsByType<UIDocument>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                VisualElement root = document.rootVisualElement;
                if (root?.panel == null) continue;
                Vector2 panel = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
                VisualElement hit = root.panel.Pick(panel);
                if (hit != null && hit != root) return true;
            }
            return false;
        }
    }
}
