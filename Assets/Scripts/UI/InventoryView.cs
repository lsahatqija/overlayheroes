using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using PointerType = UnityEngine.UIElements.PointerType;

namespace OverlayHeroes.Runtime
{
    internal sealed class InventoryView
    {
        const int Columns = 9;
        const int MinimumRows = 3;
        const float MinimumSlotSize = 48f;
        readonly Func<IReadOnlyList<Hero>> getParty;
        readonly VisualElement layer;
        readonly VisualElement window;
        readonly VisualElement heroes;
        readonly ScrollView grid;
        readonly Label count;
        readonly Button sellAll;
        readonly DropdownField sort;
        readonly Button sortDirection;
        bool descending = true;
        float gridSlotSize = MinimumSlotSize;
        readonly ItemInspectorView inspector;
        readonly VisualElement contextLayer;
        readonly VisualElement contextMenu;
        readonly VisualElement confirmationLayer;
        readonly VisualElement confirmation;
        readonly Label confirmationText;
        readonly Label status;
        CampaignGameMode campaign;
        InventorySnapshot snapshot;
        VisualElement hoveredSlot;
        OwnedItem dragItem;
        int dragPointer;
        Vector2 dragStart;
        VisualElement preview;
        string comparisonItemId;
        Action confirm;
        string contextItemId;
        Vector2 contextPosition;

        internal InventoryView(VisualElement root, Func<IReadOnlyList<Hero>> getParty)
        {
            this.getParty = getParty;
            layer = new VisualElement { name = "inventoryLayer", pickingMode = PickingMode.Ignore, focusable = true };
            layer.StretchToParentSize();
            layer.AddToClassList("inventory-layer");
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI Toolkit/WaveRewards"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI Toolkit/Inventory"));
            root.Add(layer);

            var drawer = new VisualElement { pickingMode = PickingMode.Ignore };
            drawer.AddToClassList("inventory-drawer");
            layer.Add(drawer);
            heroes = new VisualElement { name = "inventoryHeroes", pickingMode = PickingMode.Ignore };
            heroes.AddToClassList("inventory-heroes");
            drawer.Add(heroes);
            window = new VisualElement { name = "inventoryWindow" };
            window.AddToClassList("rpg-panel");
            window.AddToClassList("inventory-window");
            drawer.Add(window);
            var title = new Label("Inventory");
            title.AddToClassList("rpg-title");
            window.Add(title);

            var body = Line(window);
            body.AddToClassList("inventory-body");
            var actions = new VisualElement();
            actions.AddToClassList("inventory-sidebar");
            actions.AddToClassList("drawer-close-actions");
            window.Add(actions);
            actions.Add(CreateButton("Close", Close));
            sellAll = CreateButton("Sell All", () =>
            {
                long revision = snapshot.Revision;
                campaign.Inventory.SellAll(revision);
                Refresh(campaign);
            });
            actions.Add(sellAll);
            var autoSellRow = Line(actions);
            autoSellRow.Add(new Label("Auto-Sell"));
            var autoSell = new Toggle
            {
                value = CampaignInventory.AutoSell,
                tooltip = "Sell the lowest-value unequipped items when claiming would exceed capacity. Favorites are protected."
            };
            autoSell.AddToClassList("rpg-toggle");
            autoSell.RegisterValueChangedCallback(evt => CampaignInventory.AutoSell = evt.newValue);
            autoSellRow.Add(autoSell);

            var collection = new VisualElement();
            collection.AddToClassList("inventory-collection");
            body.Add(collection);
            var controls = Line(collection);
            controls.AddToClassList("inventory-sort-controls");
            count = new Label { name = "inventoryCount" };
            controls.Add(count);
            sort = new DropdownField(new List<string> { "Rarity", "Level", "Value" }, 0);
            sort.AddToClassList("rpg-dropdown");
            sort.RegisterValueChangedCallback(_ => BuildGrid());
            controls.Add(sort);
            sortDirection = CreateButton("↓", () =>
            {
                descending = !descending;
                UpdateSortDirection();
                BuildGrid();
            });
            sortDirection.AddToClassList("inventory-sort-direction");
            UpdateSortDirection();
            controls.Add(sortDirection);

            grid = new ScrollView(ScrollViewMode.VerticalAndHorizontal) { name = "inventoryGrid" };
            grid.AddToClassList("inventory-grid");
            grid.style.maxHeight = gridSlotSize * MinimumRows;
            grid.contentViewport.style.overflow = Overflow.Hidden;
            collection.Add(grid);
            grid.contentViewport.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                float slotSize = Mathf.Max(MinimumSlotSize, Mathf.Floor(evt.newRect.width / Columns));
                if (slotSize == gridSlotSize)
                    return;
                gridSlotSize = slotSize;
                grid.style.maxHeight = gridSlotSize * MinimumRows;
                foreach (VisualElement row in grid.contentContainer.Children())
                    SizeGridRow(row);
            });
            status = new Label { name = "inventoryStatus" };
            window.Add(status);
            inspector = new ItemInspectorView();
            layer.Add(inspector);
            contextLayer = new VisualElement { name = "inventoryContextLayer" };
            contextLayer.StretchToParentSize();
            layer.Add(contextLayer);
            contextMenu = new VisualElement { name = "inventoryItemMenu" };
            contextMenu.AddToClassList("rpg-panel");
            contextMenu.AddToClassList("inventory-item-menu");
            contextLayer.Add(contextMenu);
            contextMenu.RegisterCallback<GeometryChangedEvent>(_ => PositionContextMenu());
            contextLayer.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.target == contextLayer)
                    CloseContextMenu();
            });
            CloseContextMenu();

            confirmationLayer = new VisualElement { name = "inventoryConfirmation" };
            confirmationLayer.StretchToParentSize();
            confirmationLayer.AddToClassList("item-inspector-overlay");
            layer.Add(confirmationLayer);
            confirmation = Line(confirmationLayer);
            confirmation.AddToClassList("rpg-panel");
            confirmation.AddToClassList("inventory-controls");
            confirmation.AddToClassList("inventory-confirmation-panel");
            confirmationText = new Label();
            confirmation.Add(confirmationText);
            confirmation.Add(CreateButton("Confirm", () =>
            {
                Action action = confirm;
                CancelConfirmation();
                action?.Invoke();
                Refresh(campaign);
            }));
            confirmation.Add(CreateButton("Cancel", CancelConfirmation));
            CancelConfirmation();

            layer.RegisterCallback<PointerMoveEvent>(MoveDrag);
            layer.RegisterCallback<PointerUpEvent>(FinishDrag);
            layer.RegisterCallback<PointerCancelEvent>(_ => CancelDrag());
            layer.RegisterCallback<PointerCaptureOutEvent>(_ => CancelDrag());
            layer.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Escape)
                    return;
                if (dragItem != null)
                    CancelDrag();
                else if (confirm != null)
                    CancelConfirmation();
                else if (contextItemId != null)
                    CloseContextMenu();
                else if (hoveredSlot != null)
                    CloseHoverInspect();
                else
                    Close();
                evt.StopPropagation();
            }, TrickleDown.TrickleDown);
            Close();
        }

        internal void Toggle(CampaignGameMode current)
        {
            if (campaign != null)
                Close();
            else
                Open(current);
        }

        internal void Open(CampaignGameMode current)
        {
            if (current == null)
                return;
            current.OpenInventoryDuringRewards();
            campaign = current;
            snapshot = null;
            layer.style.display = DisplayStyle.Flex;
            layer.BringToFront();
            Refresh(current);
            layer.Focus();
        }

        void Close()
        {
            CancelDrag();
            CancelConfirmation();
            CloseContextMenu();
            hoveredSlot = null;
            inspector.Close();
            campaign = null;
            snapshot = null;
            layer.style.display = DisplayStyle.None;
        }

        internal void Refresh(CampaignGameMode current)
        {
            if (campaign == null)
                return;
            if (!ReferenceEquals(campaign, current))
            {
                Close();
                return;
            }
            if (snapshot?.Revision == current.Inventory.Revision)
                return;

            CancelDrag();
            if (confirm != null)
                CancelConfirmation();
            snapshot = current.Inventory.Snapshot();
            count.text = $"{snapshot.Items.Count} / {CampaignInventory.Capacity}";
            sellAll.SetEnabled(snapshot.Items.Any(item => item.hero == HeroClass.None &&
                !item.favorite && !IsPending(item)));
            status.text = snapshot.PendingItemIds.Count > 0 ? "Equipment changes pending until the active effect ends." : "";
            status.style.display = snapshot.PendingItemIds.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            BuildHeroes();
            BuildGrid();
            if (contextItemId != null)
                OpenContextMenu(contextItemId, contextPosition);
        }

        IEnumerable<Hero> LivingHeroes() => (getParty() ?? Array.Empty<Hero>())
            .Where(hero => hero != null && hero.IsAlive);

        void BuildHeroes()
        {
            heroes.Clear();
            foreach (Hero hero in LivingHeroes())
            {
                var data = hero.GetHeroData();
                var section = Line(heroes);
                section.AddToClassList("rpg-panel");
                section.AddToClassList("inventory-hero");
                var portrait = new VisualElement { tooltip = data.HeroName };
                portrait.AddToClassList("inventory-portrait");
                ToolkitView.SetSprite(portrait, data.heroPortrait);
                if (data.heroPortrait == null)
                    portrait.Add(new Label(data.HeroName));
                section.Add(portrait);
                for (int slot = 0; slot < CampaignInventory.SlotsPerHero; slot++)
                {
                    OwnedItem item = snapshot.Items.FirstOrDefault(owned => owned.hero == data.HeroClass &&
                        owned.slot == slot);
                    VisualElement cell = MakeSlot(item);
                    cell.userData = new EquipmentSlot(data.HeroClass, slot, item?.item.instanceId);
                    section.Add(cell);
                }
            }
        }

        void BuildGrid()
        {
            if (snapshot == null)
                return;
            grid.Clear();
            Func<OwnedItem, int> key = sort.index switch
            {
                1 => item => item.item.level,
                2 => item => item.item.essenceSaleValue,
                _ => item => (int)item.item.rarity
            };
            IEnumerable<OwnedItem> items = snapshot.Items.Where(item => item.hero == HeroClass.None);
            OwnedItem[] sorted = (descending ? items.OrderByDescending(key) : items.OrderBy(key)).ToArray();
            int rows = Math.Max(MinimumRows, (sorted.Length + Columns - 1) / Columns);
            for (int row = 0; row < rows; row++)
            {
                var line = Line(grid);
                line.AddToClassList("inventory-grid-row");
                for (int column = 0; column < Columns; column++)
                {
                    int index = row * Columns + column;
                    line.Add(MakeSlot(index < sorted.Length ? sorted[index] : null));
                }
                SizeGridRow(line);
            }
        }

        void SizeGridRow(VisualElement row)
        {
            row.style.height = gridSlotSize;
            foreach (VisualElement cell in row.Children())
            {
                cell.style.width = gridSlotSize;
                cell.style.height = gridSlotSize;
            }
        }

        void UpdateSortDirection()
        {
            sortDirection.text = descending ? "↓" : "↑";
            sortDirection.tooltip = descending ? "Switch to ascending order" : "Switch to descending order";
        }

        VisualElement MakeSlot(OwnedItem item)
        {
            VisualElement slot = MakeIcon(item);
            if (item == null)
                return slot;

            slot.AddToClassList("inventory-item-slot");
            bool pending = IsPending(item);
            slot.EnableInClassList("inventory-pending", pending);
            slot.RegisterCallback<PointerEnterEvent>(evt =>
            {
                if (evt.pointerType != PointerType.mouse || dragItem != null || confirm != null ||
                    contextItemId != null)
                    return;

                hoveredSlot = slot;
                inspector.Show(item.item, onHover: true);
            });
            slot.RegisterCallback<PointerLeaveEvent>(evt =>
            {
                if (evt.pointerType == PointerType.mouse && hoveredSlot == slot)
                    CloseHoverInspect();
            });
            slot.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                if (hoveredSlot == slot)
                    CloseHoverInspect();
            });
            slot.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (confirm != null)
                    return;
                if (evt.button == 1)
                {
                    OpenContextMenu(item.item.instanceId, layer.WorldToLocal(evt.position));
                    layer.Focus();
                    evt.StopPropagation();
                }
                else if (evt.button == 0 && !pending && dragItem == null)
                {
                    CloseHoverInspect();
                    CloseContextMenu();
                    layer.Focus();
                    dragItem = item;
                    dragPointer = evt.pointerId;
                    dragStart = evt.position;
                    layer.CapturePointer(dragPointer);
                    layer.pickingMode = PickingMode.Position;
                    evt.StopPropagation();
                }
            });
            return slot;
        }

        static VisualElement MakeIcon(OwnedItem item)
        {
            if (item == null)
            {
                var empty = new VisualElement();
                empty.AddToClassList("reward-item-slot");
                ToolkitView.SetSprite(empty, RuntimeAssets.Catalog?.emptyItemSlot);
                return empty;
            }
            var icon = ItemInspectorView.CreateIcon(item.item, showLevel: true);
            if (item.favorite)
            {
                var star = new Label("★") { pickingMode = PickingMode.Ignore };
                star.AddToClassList("inventory-favorite");
                icon.Add(star);
            }
            return icon;
        }

        void OpenContextMenu(string itemId, Vector2 position)
        {
            CloseHoverInspect();
            OwnedItem item = snapshot.Items.FirstOrDefault(owned => owned.item.instanceId == itemId);
            if (item == null)
            {
                CloseContextMenu();
                return;
            }
            contextItemId = itemId;
            contextPosition = position;
            contextLayer.style.display = DisplayStyle.Flex;
            contextLayer.BringToFront();
            contextMenu.Clear();
            PositionContextMenu();

            bool pending = IsPending(item);
            long revision = snapshot.Revision;
            AddAction(contextMenu, item.favorite ? "Remove Favorite" : "Favorite", true,
                () => campaign.Inventory.SetFavorite(revision, itemId, !item.favorite));
            AddAction(contextMenu, $"Sell ({item.item.essenceSaleValue})", !pending, () =>
            {
                void Sell() => campaign.Inventory.Sell(revision, itemId);
                if (item.favorite)
                    Ask($"Sell Favorite {ItemInspectorView.DisplayName(item.item)}?", Sell);
                else
                    Sell();
            });
            if (item.hero != HeroClass.None)
                AddAction(contextMenu, "Unequip", !pending, () => campaign.Inventory.Unequip(revision, itemId));
            var equipActions = new VisualElement { name = "inventoryEquipActions" };
            contextMenu.Add(equipActions);
            foreach (Hero member in LivingHeroes())
            {
                HeroClass hero = member.GetHeroData()?.HeroClass ?? HeroClass.None;
                if (hero == HeroClass.None)
                    continue;
                int freeSlot = Enumerable.Range(0, CampaignInventory.SlotsPerHero)
                    .Where(slot => campaign.Inventory.IsSlotAvailable(hero, slot)).DefaultIfEmpty(-1).First();
                AddAction(equipActions, $"Equip to {hero}", !pending && hero != item.hero && freeSlot >= 0,
                    () => campaign.Inventory.Equip(revision, itemId, hero, freeSlot));
            }
        }

        void CloseHoverInspect()
        {
            if (hoveredSlot == null)
                return;

            hoveredSlot = null;
            inspector.Close();
        }

        void PositionContextMenu()
        {
            if (contextItemId == null)
                return;
            float width = contextMenu.layout.width;
            float height = contextMenu.layout.height;
            contextMenu.style.left = Mathf.Clamp(contextPosition.x, 0, Mathf.Max(0, layer.layout.width - width));
            contextMenu.style.top = Mathf.Clamp(contextPosition.y, 0, Mathf.Max(0, layer.layout.height - height));
        }

        void CloseContextMenu()
        {
            contextItemId = null;
            contextLayer.style.display = DisplayStyle.None;
            contextMenu.Clear();
        }

        bool IsPending(OwnedItem item) => snapshot.PendingItemIds.Contains(item.item.instanceId);

        void AddAction(VisualElement parent, string label, bool enabled, Action action)
        {
            var button = CreateButton(label, () =>
            {
                CloseContextMenu();
                layer.Focus();
                action();
                Refresh(campaign);
            });
            button.SetEnabled(enabled);
            parent.Add(button);
        }

        static Button CreateButton(string label, Action action)
        {
            var button = new Button(action) { text = label };
            button.AddToClassList("rpg-button");
            return button;
        }

        void MoveDrag(PointerMoveEvent evt)
        {
            if (dragItem == null || evt.pointerId != dragPointer)
                return;
            Vector2 position = evt.position;
            if (preview == null)
            {
                if ((position - dragStart).sqrMagnitude < 25f)
                    return;
                preview = MakeIcon(dragItem);
                preview.AddToClassList("inventory-drag");
                preview.usageHints = UsageHints.DynamicTransform;
                ToolkitView.SetHierarchyPicking(preview, false);
                layer.Add(preview);
            }
            Vector2 local = layer.WorldToLocal(position);
            preview.style.translate = new Translate(local.x + 8f, local.y + 8f);
            UpdateDragComparison(position);
            evt.StopPropagation();
        }

        void UpdateDragComparison(Vector2 position)
        {
            string itemId = null;
            for (var target = layer.panel.Pick(position); target != null && target != layer; target = target.parent)
            {
                if (target.userData is EquipmentSlot slot)
                {
                    itemId = slot.ItemId;
                    break;
                }
            }
            if (itemId == dragItem.item.instanceId)
                itemId = null;
            if (itemId == comparisonItemId)
                return;

            comparisonItemId = itemId;
            var equipped = itemId == null ? null : snapshot.Items.FirstOrDefault(item => item.item.instanceId == itemId);
            if (equipped == null)
                inspector.Close();
            else
            {
                inspector.ShowComparison(dragItem.item, equipped.item);
                preview.BringToFront();
            }
        }

        void FinishDrag(PointerUpEvent evt)
        {
            if (dragItem == null || evt.pointerId != dragPointer || evt.button != 0)
                return;
            OwnedItem source = dragItem;
            var target = preview != null ? window.panel.Pick(evt.position) : null;
            CancelDrag();
            long revision = snapshot.Revision;
            string id = source.item.instanceId;
            while (target != null && target != layer)
            {
                if (target.userData is EquipmentSlot slot)
                {
                    if (slot.ItemId == id)
                        break;
                    void Equip() => campaign.Inventory.Equip(revision, id, slot.Hero, slot.Index, slot.ItemId);
                    if (slot.ItemId == null)
                    {
                        if (campaign.Inventory.IsSlotAvailable(slot.Hero, slot.Index))
                            Equip();
                    }
                    else if (!snapshot.PendingItemIds.Contains(slot.ItemId))
                        Equip();
                    break;
                }
                if (target == grid && source.hero != HeroClass.None)
                {
                    campaign.Inventory.Unequip(revision, id);
                    break;
                }
                target = target.parent;
            }
            Refresh(campaign);
            evt.StopPropagation();
        }

        void CancelDrag()
        {
            dragItem = null;
            if (comparisonItemId != null)
            {
                comparisonItemId = null;
                inspector.Close();
            }
            preview?.RemoveFromHierarchy();
            preview = null;
            layer.pickingMode = PickingMode.Ignore;
            if (layer.HasPointerCapture(dragPointer))
                layer.ReleasePointer(dragPointer);
        }

        void Ask(string prompt, Action action)
        {
            confirm = action;
            confirmationText.text = prompt;
            confirmationLayer.style.display = DisplayStyle.Flex;
            confirmationLayer.BringToFront();
        }

        void CancelConfirmation()
        {
            confirm = null;
            confirmationLayer.style.display = DisplayStyle.None;
        }

        static VisualElement Line(VisualElement parent)
        {
            var line = new VisualElement();
            line.AddToClassList("inventory-line");
            parent.Add(line);
            return line;
        }

        readonly struct EquipmentSlot
        {
            internal readonly HeroClass Hero;
            internal readonly int Index;
            internal readonly string ItemId;

            internal EquipmentSlot(HeroClass hero, int index, string itemId)
            {
                Hero = hero;
                Index = index;
                ItemId = itemId;
            }
        }
    }
}
