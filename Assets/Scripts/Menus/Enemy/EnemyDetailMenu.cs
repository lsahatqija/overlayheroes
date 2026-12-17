using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using System;

namespace OverlayHeroes.Runtime
{
    public sealed class EnemyDetailMenu : MonoBehaviour
    {
        VisualElement root;
        VisualElement detailBook;
        Label enemyClass;
        Label enemyRank;
        Label enemyTags;
        VisualElement portrait;
        VisualElement attributes;
        VisualElement stats;
        VisualElement abilities;
        IDisposable inspectSubscription;

        void Start()
        {
            root = ToolkitView.Mount(this, "EnemyDetail", 50f).Q("root");
            detailBook = root.Q("detailBook");
            enemyClass = root.Q<Label>("enemyClass");
            enemyRank = root.Q<Label>("enemyRank");
            enemyTags = root.Q<Label>("enemyTags");
            portrait = root.Q("enemyPortrait");
            attributes = root.Q("attributes");
            stats = root.Q("stats");
            abilities = root.Q("abilities");
            ActorDetailDisplay.BindTabs(root);
            root.Q<Button>("closeButton").clicked += Close;
            inspectSubscription = RuntimeEvents.EnemyInspect.Subscribe(Open);
            ToolkitView.SetOpen(root, false);
            ToolkitView.SetHierarchyPicking(detailBook, false);
            root.pickingMode = PickingMode.Ignore;
        }

        void Open(Enemy enemy)
        {
            if (enemy == null) return;
            EnemyData data = enemy.GetEnemyData();
            enemyClass.text = data.EnemyName;
            enemyRank.text = data.EnemyType.ToString();
            enemyTags.text = string.Join(" · ", data.enemyTags.Select(tag => tag.ToString()));
            Sprite fallback = enemy.GetComponentInChildren<SpriteRenderer>()?.sprite;
            ToolkitView.SetSprite(portrait, data.DetailArt != null ? data.DetailArt : fallback);
            FillAttributes(enemy.GetAttributes());
            FillStats(enemy.GetCurrentStats());
            ActorDetailDisplay.ShowAbilities(abilities, data.abilities);
            ToolkitView.SetOpen(root, true);
            ToolkitView.SetHierarchyPicking(detailBook, true);
            root.pickingMode = PickingMode.Ignore;
        }

        void Close()
        {
            ToolkitView.SetOpen(root, false);
            ToolkitView.SetHierarchyPicking(detailBook, false);
            root.pickingMode = PickingMode.Ignore;
        }

        public void CloseMenu()
        {
            if (root?.ClassListContains("is-open") == true)
                Close();
        }

        void FillAttributes(Attributes value) => StatDisplay.ShowAttributes(attributes, value);

        void FillStats(ActorStats value) => StatDisplay.ShowStats(stats, value);

        void OnDestroy() => inspectSubscription?.Dispose();
    }
}
