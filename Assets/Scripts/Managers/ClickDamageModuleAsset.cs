using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{
    [CreateAssetMenu(menuName = "Overlay Heroes/Game Mode Modules/Click Damage")]
    public sealed class ClickDamageModuleAsset : GameModeModuleAsset
    {
        internal override IGameModeModule Create(EnemyManager enemies, Func<bool> isCombatActive) =>
            new ClickDamageModule(enemies, isCombatActive);

        sealed class ClickDamageModule : IGameModeModule
        {
            const float Damage = 1f;
            const double CooldownSeconds = 0.25d;
            readonly EnemyManager enemies;
            readonly Func<bool> isCombatActive;
            readonly GameObject inputObject;
            readonly EnemyHitSurface hitSurface;
            double readyAt;

            internal ClickDamageModule(EnemyManager enemies, Func<bool> isCombatActive)
            {
                this.enemies = enemies;
                this.isCombatActive = isCombatActive;
                inputObject = new GameObject("Click Damage Input");
                inputObject.SetActive(false);
                var document = inputObject.AddComponent<UIDocument>();
                document.panelSettings = RuntimeAssets.Catalog.panelSettings;
                document.sortingOrder = -1f;
                inputObject.SetActive(true);

                VisualElement root = document.rootVisualElement;
                root.pickingMode = PickingMode.Ignore;
                root.StretchToParentSize();
                hitSurface = new EnemyHitSurface(HitsWorldTarget);
                root.Add(hitSurface);
            }

            public void Dispose()
            {
                hitSurface.RemoveFromHierarchy();
                UnityEngine.Object.Destroy(inputObject);
            }

            public void Tick()
            {
                if (!Input.GetMouseButtonDown(0) || !IsReady)
                    return;

                Vector2 screen = Input.mousePosition;
                if (!AllowsWorldClick(screen))
                    return;

                Enemy target = FindTarget(screen);
                // The normal damage command publishes the hit consumed by DamageNumbersService.
                if (target != null && CombatCommands.ApplyDamage(new DamageInfo(null, target, Damage, 0f, 1f,
                    DamageType.Physical, false) { FixedAmount = true }) > 0f)
                    readyAt = Time.timeAsDouble + CooldownSeconds;
            }

            bool IsReady => isCombatActive() && Time.timeAsDouble >= readyAt;
            bool HitsWorldTarget(Vector2 screen) => IsReady && FindTarget(screen) != null;

            bool AllowsWorldClick(Vector2 screen)
            {
                IPanel panel = hitSurface.panel;
                if (panel == null)
                    return false;

                Vector2 point = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
                for (VisualElement hit = panel.Pick(point); hit != null; hit = hit.parent)
                    if (hit == hitSurface || hit.ClassListContains("enemy-status-hud"))
                        return true;

                return false;
            }

            Enemy FindTarget(Vector2 screen)
            {
                Camera camera = Camera.main;
                if (camera == null || !camera.pixelRect.Contains(screen))
                    return null;

                Enemy target = null;
                int bestLayer = int.MinValue;
                int bestOrder = int.MinValue;
                Ray ray = camera.ScreenPointToRay(screen);
                foreach (RaycastHit2D hit in Physics2D.GetRayIntersectionAll(ray))
                {
                    Enemy candidate = hit.collider.GetComponentInParent<Enemy>();
                    if (candidate == null || !candidate.CanReceiveAbilityEffects || enemies.IndexOf(candidate) < 0)
                        continue;

                    SpriteRenderer sprite = candidate.GetComponentInChildren<SpriteRenderer>();
                    int layer = sprite != null ? SortingLayer.GetLayerValueFromID(sprite.sortingLayerID) : 0;
                    int order = sprite != null ? sprite.sortingOrder : 0;
                    if (target != null && (layer < bestLayer || (layer == bestLayer && order <= bestOrder)))
                        continue;

                    target = candidate;
                    bestLayer = layer;
                    bestOrder = order;
                }

                return target != null && target.GetCombatantState().Health > Damage ? target : null;
            }

            sealed class EnemyHitSurface : VisualElement
            {
                readonly Predicate<Vector2> hitsEnemy;

                internal EnemyHitSurface(Predicate<Vector2> hitsEnemy)
                {
                    this.hitsEnemy = hitsEnemy;
                    this.StretchToParentSize();
                }

                public override bool ContainsPoint(Vector2 localPoint) =>
                    base.ContainsPoint(localPoint) && hitsEnemy(Input.mousePosition);
            }
        }
    }
}
