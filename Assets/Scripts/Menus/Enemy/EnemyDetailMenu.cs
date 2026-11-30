using System.Collections.Generic;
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
            enemyClass.text = data.EnemyClass;
            enemyRank.text = data.EnemyType.ToString();
            enemyTags.text = string.Join(" · ", data.enemyTags.Select(tag => tag.ToString()));
            Sprite fallback = enemy.GetComponentInChildren<SpriteRenderer>()?.sprite;
            ToolkitView.SetSprite(portrait, data.DetailArt != null ? data.DetailArt : fallback);
            FillAttributes(enemy.GetAttributes());
            FillStats(enemy.GetCurrentStats());
            FillAbilities(data.abilities);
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

        public void CloseMenu() => Close();

        void FillAttributes(Attributes value) => StatDisplay.ShowAttributes(attributes, value);

        void FillStats(ActorStats value) => StatDisplay.ShowStats(stats, value);

                void FillAbilities(List<Ability> values)
        {
            abilities.Clear();
            foreach (Ability ability in values)
            {
                VisualElement row = new VisualElement();
                row.AddToClassList("ability-row");
                VisualElement icon = new VisualElement();
                icon.AddToClassList("ability-icon");
                ToolkitView.SetSprite(icon, ability.icon);
                row.Add(icon);
                string effect = ability.damage.enabled ? $"{ability.damage.type} {ability.damage.amount}"
                    : ability.healing.enabled ? $"Heal {ability.healing.amount}" : ability.status.type.ToString();
                row.Add(new Label($"{ability.abilityName}  ·  {effect}"));
                abilities.Add(row);
            }
        }

        static void Add(VisualElement parent, params string[] values)
        {
            foreach (string value in values)
            {
                Label label = new Label(value);
                label.AddToClassList("stat");
                parent.Add(label);
            }
        }

        void OnDestroy() => inspectSubscription?.Dispose();
    }
}
