using System;
using OverlayHeroes.Combat;
using OverlayHeroes.Loadouts;
using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{
    internal sealed class WaveRewardView
    {
        readonly VisualElement layer;
        readonly ScrollView list;
        readonly ItemInspectorView inspector;
        readonly VisualElement timerFill;
        readonly Label claimLabel;
        readonly Label saveError;
        readonly Button claim;
        readonly Label capacityMessage;
        CampaignGameMode campaign;
        Guid windowId;
        int itemCount = -1;

        internal WaveRewardView(VisualElement root, Action openInventory = null)
        {
            layer = new VisualElement { name = "waveRewardLayer", pickingMode = PickingMode.Ignore };
            layer.StretchToParentSize();
            layer.style.justifyContent = Justify.Center;
            layer.style.alignItems = Align.Center;
            layer.style.display = DisplayStyle.None;
            StyleSheet styles = Resources.Load<StyleSheet>("UI Toolkit/WaveRewards");
            if (styles != null)
                layer.styleSheets.Add(styles);
            root.Add(layer);

            var window = new VisualElement { name = "waveRewardWindow" };
            window.AddToClassList("reward-panel");
            layer.Add(window);
            var title = new Label("Wave rewards");
            title.AddToClassList("reward-title");
            window.Add(title);
            list = new ScrollView { name = "waveRewardItems" };
            list.AddToClassList("reward-list");
            window.Add(list);
            inspector = new ItemInspectorView();
            window.Add(inspector);
            saveError = new Label("Could not save rewards. Try again.");
            saveError.AddToClassList("reward-save-error");
            window.Add(saveError);
            capacityMessage = new Label { name = "rewardCapacity" };
            capacityMessage.AddToClassList("reward-save-error");
            window.Add(capacityMessage);

            var footer = new VisualElement();
            footer.AddToClassList("reward-footer");
            claim = new Button(() =>
            {
                if (IsCurrentWindow(campaign, windowId))
                    campaign.ClaimWaveRewards();
            }) { name = "claimRewards", tooltip = "Claim remaining items" };
            timerFill = new VisualElement { name = "claimProgress", pickingMode = PickingMode.Ignore };
            timerFill.AddToClassList("reward-progress");
            claim.Add(timerFill);
            // The label stays above the countdown fill.
            claimLabel = new Label { name = "claimLabel", pickingMode = PickingMode.Ignore };
            claim.Add(claimLabel);
            footer.Add(claim);
            var sellAll = new Button(() =>
            {
                if (IsCurrentWindow(campaign, windowId))
                    campaign.SellWaveRewards();
            }) { name = "sellAllRewards", text = "Sell All" };
            footer.Add(sellAll);
            if (openInventory != null)
                footer.Add(new Button(openInventory) { text = "Inventory" });
            window.Add(footer);

            window.RegisterCallback<PointerDownEvent>(_ => CancelCountdown(), TrickleDown.TrickleDown);
            window.RegisterCallback<KeyDownEvent>(_ => CancelCountdown(), TrickleDown.TrickleDown);
            window.RegisterCallback<WheelEvent>(_ => CancelCountdown(), TrickleDown.TrickleDown);
        }

        void CancelCountdown()
        {
            campaign?.CancelRewardTimer(windowId);
            RefreshTimer();
        }

        internal void Refresh(CampaignGameMode current)
        {
            if (current?.ShowsWaveRewards != true)
            {
                layer.style.display = DisplayStyle.None;
                campaign = null;
                windowId = Guid.Empty;
                return;
            }

            if (windowId != current.RewardWindowId || !ReferenceEquals(campaign, current))
            {
                campaign = current;
                windowId = current.RewardWindowId;
                itemCount = -1;
                inspector.Close();
            }

            layer.style.display = DisplayStyle.Flex;
            if (itemCount != current.WaveItems.Count)
                BuildRows(current);
            RefreshTimer();
        }

        void RefreshTimer()
        {
            float remaining = campaign?.RewardTimeRemaining ?? 0f;
            claimLabel.text = remaining > 0f ? $"Claim ({Mathf.CeilToInt(remaining)}s)" : "Claim";
            saveError.style.display = campaign?.RewardSaveFailed == true ? DisplayStyle.Flex : DisplayStyle.None;
            int pending = campaign?.WaveItems.Count ?? 0;
            int sales = 0;
            int claimCount = campaign?.Inventory.PreviewRewardClaim(pending, out sales) ?? 0;
            claim.SetEnabled(claimCount > 0);
            string capacity = claimCount == 0
                ? "Inventory full. Sell items or enable Auto-Sell to claim."
                : claimCount < pending ? $"{claimCount} of {pending} rewards fit. The rest will stay here." : "";
            if (sales > 0)
                capacity = (capacity + $" Auto-Sell will sell {sales} from inventory.").TrimStart();
            capacityMessage.text = capacity;
            capacityMessage.style.display = capacity.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            ToolkitView.SetPercentFill(timerFill, remaining / CampaignGameMode.RewardDuration);
        }

        bool IsCurrentWindow(CampaignGameMode current, Guid expectedWindow) =>
            current != null && expectedWindow != Guid.Empty && ReferenceEquals(current, campaign) &&
            expectedWindow == current.RewardWindowId;

        void BuildRows(CampaignGameMode current)
        {
            list.Clear();
            itemCount = current.WaveItems.Count;
            Guid expectedWindow = windowId;
            foreach (RolledItem item in current.WaveItems)
            {
                var row = new VisualElement();
                row.AddToClassList("reward-row");
                row.Add(ItemInspectorView.CreateIcon(item));
                var name = new Label(ItemInspectorView.DisplayName(item));
                name.AddToClassList("reward-item-name");
                name.style.color = ItemInspectorView.RarityColor(item.rarity);
                row.Add(name);
                var sell = new Button(() =>
                {
                    if (IsCurrentWindow(current, expectedWindow))
                    {
                        if (inspector.ItemId == item.instanceId)
                            inspector.Close();
                        current.SellWaveRewards(item.instanceId);
                    }
                }) { text = $"Sell +{item.essenceSaleValue}", tooltip = "Sell for Essence" };
                row.Add(sell);
                row.RegisterCallback<PointerDownEvent>(evt =>
                {
                    if (evt.button != 1 || !IsCurrentWindow(current, expectedWindow))
                        return;
                    inspector.Show(item);
                    evt.StopPropagation();
                });
                list.Add(row);
            }
        }
    }

    internal sealed class ItemInspectorView : VisualElement
    {
        internal string ItemId { get; private set; }

        internal ItemInspectorView()
        {
            name = "itemInspector";
            AddToClassList("item-inspector");
            Close();
        }

        internal void Show(RolledItem item, VisualElement actions = null)
        {
            Clear();
            ItemId = item.instanceId;
            style.display = DisplayStyle.Flex;

            var heading = new VisualElement();
            heading.AddToClassList("reward-row");
            heading.Add(CreateIcon(item));
            var title = new Label(DisplayName(item));
            title.AddToClassList("reward-item-name");
            title.style.color = RarityColor(item.rarity);
            heading.Add(title);
            var close = new Button(Close) { text = "Close" };
            if (actions != null)
                close.AddToClassList("rpg-button");
            heading.Add(close);
            Add(heading);
            Add(new Label($"{item.itemTypeId} · {item.rarity} · Level {item.level} · {item.essenceSaleValue} Essence"));

            var properties = new ScrollView();
            properties.AddToClassList("item-inspector-properties");
            if (item.effects != null)
                foreach (RolledItemEffect effect in item.effects)
                {
                    properties.Add(new Label($"{effect.nameKey} · {effect.activation}"));
                    if (effect.cooldownSeconds > 0)
                        properties.Add(new Label($"Cooldown {effect.cooldownSeconds:0.##}s"));
                    if (effect.charges > 0)
                        properties.Add(new Label($"Charges {effect.charges}"));
                    if (effect.modifiers == null)
                        continue;
                    foreach (RolledItemModifier modifier in effect.modifiers)
                    {
                        string value = modifier.operation == ModifierOperation.Multiply
                            ? $"×{modifier.value:0.####} ({modifier.value - 1f:+0.##%;-0.##%;0%})"
                            : $"{modifier.operation} {modifier.value:+0.####;-0.####;0}";
                        properties.Add(new Label($"{modifier.stat}  {value}"));
                    }
                }
            Add(properties);
            if (actions != null)
                Add(actions);
        }

        internal void Close()
        {
            ItemId = null;
            style.display = DisplayStyle.None;
        }

        internal static string DisplayName(RolledItem item)
        {
            string result = item.nameKey;
            if (item.effects == null)
                return result;
            foreach (RolledItemEffect effect in item.effects)
                result = effect.kind == ItemAffixKind.Prefix ? $"{effect.nameKey} {result}" : $"{result} {effect.nameKey}";
            return result;
        }

        internal static VisualElement CreateIcon(RolledItem item)
        {
            var slot = new VisualElement();
            slot.AddToClassList("reward-item-slot");
            var content = RuntimeAssets.Catalog;
            int index = (int)item.rarity;
            if (content?.itemRaritySlots != null && index >= 0 && index < content.itemRaritySlots.Length)
                ToolkitView.SetSprite(slot, content.itemRaritySlots[index]);
            var icon = new VisualElement();
            icon.AddToClassList("reward-item-icon");
            ToolkitView.SetSprite(icon, content?.items?.ResolveIcon(item));
            slot.Add(icon);
            return slot;
        }

        internal static Color RarityColor(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Uncommon => new Color(.53f, .85f, .54f),
            ItemRarity.Rare => new Color(.49f, .76f, 1f),
            ItemRarity.Epic => new Color(.80f, .62f, 1f),
            ItemRarity.Legendary => new Color(1f, .75f, .37f),
            ItemRarity.Unique => new Color(1f, .59f, .51f),
            _ => new Color(.92f, .90f, .86f)
        };
    }
}
