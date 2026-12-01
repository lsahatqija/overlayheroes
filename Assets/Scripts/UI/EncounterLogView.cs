using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{
    internal sealed class EncounterLogView
    {
        readonly VisualElement root;
        readonly ScrollView scroll;
        readonly Label notice;
        readonly Button jump;
        readonly Button summary;
        readonly Button all;
        readonly Dictionary<long, Label> rows = new Dictionary<long, Label>();
        bool showAll;
        bool follow = true;
        int version = -1;
        long firstSequence;
        float? pendingOffset;

        internal EncounterLogView(VisualElement root)
        {
            this.root = root;
            scroll = root.Q<ScrollView>("logRows");
            notice = root.Q<Label>("logNotice");
            jump = root.Q<Button>("logJump");
            summary = root.Q<Button>("logSummary");
            all = root.Q<Button>("logAll");
            summary.clicked += () => SetFilter(false);
            all.clicked += () => SetFilter(true);
            jump.clicked += () =>
            {
                follow = true;
                RestoreScroll();
            };
            scroll.verticalScroller.valueChanged += value =>
            {
                if (pendingOffset.HasValue) return;
                follow = value >= scroll.verticalScroller.highValue - 2f;
                ToolkitView.SetVisible(jump, !follow);
            };
            scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => RestoreScroll());
            SetFilter(false);
        }

        void SetFilter(bool includeDetail)
        {
            showAll = includeDetail;
            summary.EnableInClassList("log-selected", !showAll);
            all.EnableInClassList("log-selected", showAll);
            follow = true;
            scroll.Clear();
            rows.Clear();
            firstSequence = 0;
            version = -1;
            Refresh();
        }

        internal void Refresh()
        {
            if (version == EncounterLog.Version) return;
            version = EncounterLog.Version;
            var entries = EncounterLog.Entries;
            long first = entries.Count == 0 ? 0 : entries[0].Sequence;
            float offset = scroll.scrollOffset.y;
            for (long sequence = firstSequence; sequence < first; sequence++)
            {
                if (!rows.TryGetValue(sequence, out Label removed)) continue;
                if (!float.IsNaN(removed.layout.height))
                    offset -= removed.layout.height;
                removed.RemoveFromHierarchy();
                rows.Remove(sequence);
            }

            firstSequence = first;
            foreach (EncounterLogEntry entry in entries)
            {
                if (entry.Detail && !showAll) continue;
                if (!rows.TryGetValue(entry.Sequence, out Label row))
                {
                    row = new Label { enableRichText = true, pickingMode = PickingMode.Ignore };
                    row.AddToClassList("log-entry");
                    scroll.Add(row);
                    rows.Add(entry.Sequence, row);
                }
                if (row.userData is int ticks && ticks == entry.Ticks) continue;
                row.text = entry.Render();
                row.userData = entry.Ticks;
            }

            notice.text = EncounterLog.Omitted ? "Older entries omitted" : "No encounter events yet";
            ToolkitView.SetVisible(notice, EncounterLog.Omitted || rows.Count == 0);
            pendingOffset = follow ? float.PositiveInfinity : Mathf.Max(0f, offset);
            root.schedule.Execute(RestoreScroll);
        }

        void RestoreScroll()
        {
            if (pendingOffset.HasValue || follow)
            {
                float offset = pendingOffset ?? float.PositiveInfinity;
                scroll.verticalScroller.value = Mathf.Min(scroll.verticalScroller.highValue, offset);
                pendingOffset = null;
                follow = scroll.verticalScroller.value >= scroll.verticalScroller.highValue - 2f;
            }
            ToolkitView.SetVisible(jump, !follow);
        }
    }
}
