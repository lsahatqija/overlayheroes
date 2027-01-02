using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{

public class TarotMenu : Menu
{
    [SerializeField] List<TarotCard> tarotCards = new List<TarotCard>();

    readonly CardSlot[] equippedSlots = new CardSlot[SavedTarotLoadout.SlotCount];
    readonly Dictionary<TarotCard, CardSlot> collectionSlots = new Dictionary<TarotCard, CardSlot>();
    VisualElement drawer;
    ScrollView cardListContent;
    VisualElement cardList;
    Button cardListButton;
    Label itemNameText;
    IDisposable equippedSubscription;
    SavedTarotLoadout loadout;
    TarotCollectionSave collection;
    int? selectedSlot;

    protected override void Start()
    {
        base.Start();
        m_root = ToolkitView.Mount(this, "TarotMenu").Q("root");
        drawer = m_root.Q("drawer");
        drawer.pickingMode = PickingMode.Ignore;
        BindCloseButtons();
        VisualElement equippedContainer = m_root.Q("equippedCards");
        cardList = m_root.Q("cardList");
        cardListContent = m_root.Q<ScrollView>("cardScroll");
        cardListContent.AddManipulator(new HorizontalDragScrollManipulator(cardListContent));
        cardListButton = m_root.Q<Button>("cardListButton");
        itemNameText = m_root.Q<Label>("itemName");
        cardListButton.clicked += ToggleCardList;

        for (int slot = 0; slot < equippedSlots.Length; slot++)
        {
            int index = slot;
            var frame = CreateSlot($"tarotSlot{index + 1}", () => ActivateSlot(index));
            equippedSlots[index] = frame;
            equippedContainer.Add(frame.Button);
        }

        foreach (TarotCard card in tarotCards)
        {
            if (card == null || collectionSlots.ContainsKey(card))
                continue;

            var frame = CreateSlot(card.cardId, () => EquipCard(card));
            collectionSlots.Add(card, frame);
            cardListContent.Add(frame.Button);
        }

        equippedSubscription = RuntimeEvents.TarotCardEquipped.Subscribe(EquipCard);
        loadout = m_GameManager?.EquippedTarot;
        if (loadout != null)
            loadout.Changed += RefreshSlots;
        SetCardListOpen(false);
        RefreshSlots();
    }

    private void OnDestroy()
    {
        equippedSubscription?.Dispose();
        if (loadout != null)
            loadout.Changed -= RefreshSlots;
    }

    public override void ToggleMenu()
    {
        base.ToggleMenu();
        drawer.pickingMode = PickingMode.Ignore;

        if (m_menuOpen)
            RefreshSlots();
        else
            SetCardListOpen(false);
    }

    public void ToggleCardList() => SetCardListOpen(!cardList.ClassListContains("is-open"));

    void SetCardListOpen(bool open)
    {
        ToolkitView.SetOpen(cardList, open);
        cardListButton.text = open ? "Hide Cards" : "Cards";
        cardListButton.tooltip = open ? "Close card collection" : "Open card collection";
        if (!open)
            selectedSlot = null;
        UpdateSlotSelection();
    }

    public void EquipCard(TarotCard card)
    {
        if (m_GameManager?.StartupReady != true || loadout == null || card == null)
            return;

        if (RankOf(card) == 0 || loadout.IsEquipped(card))
        {
            RuntimeEvents.TarotCardInspect.Publish(card);
            return;
        }

        if (loadout.TryEquip(card, selectedSlot))
            return;

        ShowItemName(Array.Exists(equippedSlots, slot => slot.Card == null)
            ? $"Could not equip {card.cardName}." : "All four tarot slots are filled.");
    }

    public void UnequipCard(int index)
    {
        if (loadout == null || index < 0)
            return;

        for (int slot = 0; slot < SavedTarotLoadout.SlotCount; slot++)
        {
            if (loadout.GetCard(slot) != null && index-- == 0)
            {
                loadout.TryUnequip(slot);
                return;
            }
        }
    }

    void ActivateSlot(int slot)
    {
        if (loadout == null)
            return;

        if (loadout.GetCard(slot) != null)
        {
            loadout.TryUnequip(slot);
            return;
        }

        selectedSlot = slot;
        SetCardListOpen(true);
    }

    public void ShowItemName(string itemName)
    {
        if (itemNameText == null)
            return;

        itemNameText.text = !string.IsNullOrEmpty(itemName) ? itemName
            : selectedSlot.HasValue ? $"Choose a card for slot {selectedSlot.Value + 1}."
            : Array.Exists(equippedSlots, slot => slot?.Card == null) ? "Select an empty slot or open the card collection."
            : "Right-click a card to inspect it.";
    }

    void RefreshSlots()
    {
        collection = null;
        if (m_GameManager != null)
            m_GameManager.TarotCollection.TryLoad(out collection);

        for (int slot = 0; slot < equippedSlots.Length; slot++)
        {
            TarotCard card = loadout?.GetCard(slot);
            equippedSlots[slot].Bind(card, RankOf(card), slot);
        }

        foreach (var pair in collectionSlots)
            pair.Value.Bind(pair.Key, RankOf(pair.Key), null, loadout?.IsEquipped(pair.Key) == true);

        if (selectedSlot.HasValue && loadout?.GetCard(selectedSlot.Value) != null)
            selectedSlot = null;

        UpdateSlotSelection();
    }

    void UpdateSlotSelection()
    {
        for (int slot = 0; slot < equippedSlots.Length; slot++)
            equippedSlots[slot].Button.EnableInClassList("is-selected", selectedSlot == slot);
        ShowItemName(null);
    }

    int RankOf(TarotCard card)
    {
        if (card == null) return 0;
        return card.ranks == null || card.ranks.Count == 0 ? 1
            : collection == null ? 0 : TarotCollectionStore.FindCard(collection, card.cardId)?.rank ?? 0;
    }

    CardSlot CreateSlot(string id, Action activate)
    {
        var frame = new CardSlot(id, activate);
        frame.Button.RegisterCallback<PointerEnterEvent>(_ => ShowItemName(frame.Card?.cardName));
        frame.Button.RegisterCallback<PointerLeaveEvent>(_ => ShowItemName(null));
        frame.Button.RegisterCallback<FocusInEvent>(_ => ShowItemName(frame.Card?.cardName));
        frame.Button.RegisterCallback<FocusOutEvent>(_ => ShowItemName(null));
        frame.Button.RegisterCallback<PointerUpEvent>(evt =>
        {
            if (evt.button == 1 && frame.Card != null)
            {
                RuntimeEvents.TarotCardInspect.Publish(frame.Card);
                evt.StopPropagation();
            }
        });
        return frame;
    }

    sealed class CardSlot
    {
        private readonly VisualElement artwork;
        private readonly Label label;
        internal Button Button { get; }
        internal TarotCard Card { get; private set; }

        internal CardSlot(string id, Action activate)
        {
            Button = new Button(activate) { name = id };
            Button.AddToClassList("tarot-slot");
            artwork = new VisualElement { pickingMode = PickingMode.Ignore };
            artwork.AddToClassList("tarot-art");
            label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList("tarot-slot-label");
            Button.Add(artwork);
            Button.Add(label);
        }

        internal void Bind(TarotCard card, int rank, int? slot, bool alreadyEquipped = false)
        {
            Card = card;
            ToolkitView.SetSprite(Button, TarotPresentation.Frame(rank));
            ToolkitView.SetSprite(artwork, card != null ? card.cardSprite : null);
            Button.EnableInClassList("is-empty", card == null);
            Button.EnableInClassList("is-locked", card != null && rank == 0);

            if (card == null)
            {
                label.text = "Empty";
                Button.tooltip = $"Slot {slot.GetValueOrDefault() + 1}: choose a card";
                return;
            }

            label.text = rank == 0 ? "Locked" : TarotPresentation.RankNumeral(rank);
            string action = slot.HasValue ? "Click to remove" : rank == 0 || alreadyEquipped ? "Click to inspect" : "Click to equip";
            string rankText = rank == 0 ? "Locked" : TarotPresentation.RankLabel(rank);
            Button.tooltip = $"{card.cardName} ({rankText}). {action}.";
        }
    }

    sealed class HorizontalDragScrollManipulator : PointerManipulator
    {
        const float DragThreshold = 5f;
        readonly ScrollView scrollView;
        Vector2 startPosition;
        Vector2 lastPosition;
        bool pressed;
        bool dragging;

        public HorizontalDragScrollManipulator(ScrollView scrollView)
        {
            this.scrollView = scrollView;
            activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse });
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button != (int)MouseButton.LeftMouse) return;
            pressed = true;
            dragging = false;
            startPosition = lastPosition = evt.position;
        }

        void OnPointerMove(PointerMoveEvent evt)
        {
            if (!pressed) return;
            Vector2 position = evt.position;
            if (!dragging && Mathf.Abs(position.x - startPosition.x) < DragThreshold) return;
            if (!dragging)
            {
                dragging = true;
                target.CapturePointer(evt.pointerId);
            }

            Scroller scroller = scrollView.horizontalScroller;
            scroller.value = Mathf.Clamp(scroller.value - (position.x - lastPosition.x), scroller.lowValue, scroller.highValue);
            lastPosition = position;
            evt.StopPropagation();
        }

        void OnPointerUp(PointerUpEvent evt)
        {
            if (!pressed || evt.button != (int)MouseButton.LeftMouse) return;
            bool wasDragging = dragging;
            pressed = dragging = false;
            if (target.HasPointerCapture(evt.pointerId))
                target.ReleasePointer(evt.pointerId);
            if (wasDragging)
                evt.StopPropagation();
        }

        void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            pressed = dragging = false;
        }
    }
}
}
