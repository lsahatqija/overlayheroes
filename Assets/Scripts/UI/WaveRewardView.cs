using System;
using System.Text.RegularExpressions;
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
            window.AddToClassList("rpg-panel");
            window.AddToClassList("reward-panel");
            layer.Add(window);
            var title = new Label("Wave rewards");
            title.AddToClassList("rpg-title");
            title.AddToClassList("reward-title");
            window.Add(title);
            list = new ScrollView { name = "waveRewardItems" };
            list.AddToClassList("reward-list");
            window.Add(list);
            inspector = new ItemInspectorView();
            layer.Add(inspector);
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
            claim.AddToClassList("rpg-button");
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
            sellAll.AddToClassList("rpg-button");
            footer.Add(sellAll);
            if (openInventory != null)
            {
                var inventory = new Button(() =>
                {
                    inspector.Close();
                    openInventory();
                }) { text = "Inventory" };
                inventory.AddToClassList("rpg-button");
                footer.Add(inventory);
            }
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
                inspector.Close();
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
                }) { name = "sellRewardItem", text = $"Sell ({item.essenceSaleValue})" };
                sell.AddToClassList("rpg-button");
                sell.AddToClassList("reward-sell-button");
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
        readonly VisualElement window;
        readonly VisualElement equippedWindow;
        internal string ItemId { get; private set; }

        internal ItemInspectorView()
        {
            name = "itemInspector";
            AddToClassList("item-inspector-overlay");
            this.StretchToParentSize();
            focusable = true;
            window = CreateWindow("itemInspectorWindow");
            Add(window);
            equippedWindow = CreateWindow("equippedItemInspectorWindow");
            Add(equippedWindow);
            RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.target == this)
                    Close();
            });
            RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Escape)
                    return;
                Close();
                evt.StopPropagation();
            });
            Close();
        }

        internal void Show(RolledItem item, bool onHover = false)
        {
            EnableInClassList("item-inspector-comparison", false);
            equippedWindow.style.display = DisplayStyle.None;
            PopulateWindow(window, item);
            ItemId = item.instanceId;
            style.backgroundColor = onHover ? new StyleColor(Color.clear) : new StyleColor(StyleKeyword.Null);
            style.display = DisplayStyle.Flex;
            BringToFront();

            if (onHover)
            {
                ToolkitView.SetHierarchyPicking(this, false);
                return;
            }

            pickingMode = PickingMode.Position;
            window.pickingMode = PickingMode.Position;
            var close = new Button(Close) { name = "closeItemInspector", tooltip = "Close item inspector" };
            close.AddToClassList("close-button");
            close.AddToClassList("item-inspector-close");
            window.Add(close);
            Focus();
        }

        internal void ShowComparison(RolledItem dragged, RolledItem equipped)
        {
            ItemId = dragged.instanceId;
            EnableInClassList("item-inspector-comparison", true);
            PopulateWindow(window, dragged, "Dragged Item");
            PopulateWindow(equippedWindow, equipped, "Equipped Item");
            equippedWindow.style.display = DisplayStyle.Flex;
            style.backgroundColor = Color.clear;
            style.display = DisplayStyle.Flex;
            ToolkitView.SetHierarchyPicking(this, false);
            BringToFront();
        }

        static VisualElement CreateWindow(string name)
        {
            var card = new VisualElement { name = name };
            card.AddToClassList("item-inspector");
            card.AddToClassList("rpg-panel");
            return card;
        }

        static void PopulateWindow(VisualElement window, RolledItem item, string caption = null)
        {
            window.Clear();
            if (caption != null)
            {
                var label = new Label(caption);
                label.AddToClassList("item-inspector-caption");
                window.Add(label);
            }

            var heading = new VisualElement();
            heading.AddToClassList("reward-row");
            var slot = CreateIcon(item, showLevel: true);
            slot.AddToClassList("item-inspector-slot");
            heading.Add(slot);
            var title = new Label(DisplayName(item));
            title.AddToClassList("reward-item-name");
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.color = RarityColor(item.rarity);
            heading.Add(title);
            window.Add(heading);

            var properties = new ScrollView();
            properties.AddToClassList("item-inspector-properties");
            if (item.effects != null)
                foreach (RolledItemEffect effect in item.effects)
                {
                    if (effect.modifiers != null)
                        foreach (RolledItemModifier modifier in effect.modifiers)
                            properties.Add(CreateEffectLine(modifier));

                    if (effect.activation == EffectActivation.Passive && effect.cooldownSeconds <= 0 && effect.charges <= 0)
                        continue;
                    string details = effect.activation.ToString();
                    if (effect.cooldownSeconds > 0)
                        details += $" · Cooldown {effect.cooldownSeconds:0.##}s";
                    if (effect.charges > 0)
                        details += $" · Charges {effect.charges}";
                    var note = new Label(details);
                    note.AddToClassList("item-effect-note");
                    properties.Add(note);
                }
            if (properties.contentContainer.childCount == 0)
                properties.Add(new Label("No effects"));
            window.Add(properties);
        }

        static VisualElement CreateEffectLine(RolledItemModifier modifier)
        {
            bool multiplier = modifier.operation == ModifierOperation.Multiply;
            bool absolute = modifier.operation == ModifierOperation.Override;
            float amount = multiplier ? modifier.value - 1f : modifier.value;
            bool percent = multiplier || modifier.stat is
                CombatStat.AttackSpeed or CombatStat.ActionSpeedMultiplier or
                CombatStat.CriticalChance or CombatStat.DodgeChance or CombatStat.Discovery or
                CombatStat.AttackDamage or CombatStat.ArcanePower or CombatStat.HolyPower or
                CombatStat.AlchemyEfficiency or CombatStat.HealingEfficiency or CombatStat.CriticalDamage or
                CombatStat.PhysicalResistance or CombatStat.ArcaneResistance or CombatStat.HolyResistance or
                CombatStat.PoisonResistance or CombatStat.FreezeResistance or CombatStat.CurseResistance or
                CombatStat.BleedResistance;
            string number = absolute
                ? "= " + amount.ToString(percent ? "0.##%" : "0.##")
                : amount.ToString(percent ? "+0.##%;-0.##%;0%" : "+0.##;-0.##;0");
            var line = new VisualElement();
            line.AddToClassList("item-effect-line");
            var value = new Label(number);
            value.AddToClassList("item-effect-value");
            if (!absolute && amount != 0f)
                value.AddToClassList(amount < 0 ? "item-effect-negative" : "item-effect-positive");
            line.Add(value);
            var stat = new Label(Regex.Replace(modifier.stat.ToString(), "(?<!^)([A-Z])", " $1"));
            stat.AddToClassList("item-effect-stat");
            line.Add(stat);
            return line;
        }

        internal void Close()
        {
            ItemId = null;
            style.display = DisplayStyle.None;
        }

        internal static string DisplayName(RolledItem item)
        {
            string result = item.nameKey;
            if (item.effects == null || item.effects.Count == 0)
                return result;

            if (item.effects.Exists(effect => !string.IsNullOrWhiteSpace(effect.prefixName)))
            {
                result = $"{AffixName(item.effects[0], true)} {result}";
                if (item.effects.Count >= 2)
                {
                    string suffix = AffixName(item.effects[1], false);
                    if (item.effects.Count >= 3)
                        suffix = $"{AffixName(item.effects[2], true)} {suffix}";
                    if (item.effects.Count >= 4)
                        suffix += $" and {AffixName(item.effects[3], false)}";
                    result += $" of {suffix}";
                }
                return result;
            }

            // Older saved rolls carry only their original name fragment and placement.
            foreach (RolledItemEffect effect in item.effects)
                result = effect.kind == ItemAffixKind.Prefix ? $"{effect.nameKey} {result}" : $"{result} {effect.nameKey}";
            return result;
        }

        private static string AffixName(RolledItemEffect effect, bool prefix)
        {
            string name = prefix ? effect.prefixName : effect.suffixName;
            if (!string.IsNullOrWhiteSpace(name))
                return name;

            name = effect.nameKey ?? string.Empty;
            return name.StartsWith("of ", StringComparison.OrdinalIgnoreCase) ? name.Substring(3) : name;
        }

        internal static VisualElement CreateIcon(RolledItem item, bool showLevel = false)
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
            if (showLevel)
            {
                var level = new Label(item.level.ToString()) { name = "itemSlotLevel", pickingMode = PickingMode.Ignore };
                level.AddToClassList("item-slot-level");
                slot.Add(level);
            }
            return slot;
        }

        internal static Color RarityColor(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Uncommon => new Color(.12f, .31f, .14f),
            ItemRarity.Rare => new Color(.11f, .24f, .43f),
            ItemRarity.Epic => new Color(.32f, .16f, .43f),
            ItemRarity.Legendary => new Color(.43f, .24f, .06f),
            ItemRarity.Unique => new Color(.48f, .13f, .11f),
            _ => new Color(.16f, .10f, .07f)
        };
    }
}
