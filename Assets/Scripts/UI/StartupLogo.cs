using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{
    internal static class StartupLogo
    {
        public static IEnumerator Play(MonoBehaviour owner)
        {
            const float zoomIn = 1f;
            const float hold = 6f;
            const float zoomOut = 1f;
            const float holdEnd = zoomIn + hold;

            var sprite = Resources.Load<Sprite>("Art/Ivory Heroes of Arbarea logo");
            if (sprite == null)
                yield break;

            VisualElement root = ToolkitView.Mount(owner, "StartupLogo", 150f);
            VisualElement overlay = root.Q("startupLogo");
            VisualElement logo = overlay?.Q("logo");
            if (logo == null)
                yield break;

            ToolkitView.SetSprite(logo, sprite);
            logo.style.scale = new Scale(Vector2.zero);
            var document = owner.GetComponent<UIDocument>();
            while (document.rootVisualElement == root && overlay.parent != null &&
                   (overlay.panel == null || !(logo.layout.width > 0f && logo.layout.height > 0f)))
                yield return null;

            float elapsed = 0f;
            while (elapsed < holdEnd + zoomOut && overlay.panel != null)
            {
                float scale;
                if (elapsed < zoomIn)
                {
                    float remaining = 1f - elapsed / zoomIn;
                    scale = 1f - remaining * remaining * remaining;
                }
                else if (elapsed < holdEnd)
                {
                    float phase = (elapsed - zoomIn) * 2f * Mathf.PI / 3f;
                    scale = 1f + 0.0125f * (1f - Mathf.Cos(phase));
                }
                else
                {
                    float progress = (elapsed - holdEnd) / zoomOut;
                    float eased = progress * progress;
                    scale = 1f - eased;
                    logo.style.rotate = new Rotate(Angle.Degrees(180f * eased));
                }

                logo.style.scale = new Scale(new Vector2(scale, scale));
                yield return null;
                // A stalled frame should not consume an entire phase of the animation.
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            }

            if (overlay.parent != null)
                overlay.RemoveFromHierarchy();
        }
    }
}
