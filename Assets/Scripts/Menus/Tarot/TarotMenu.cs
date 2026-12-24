using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UIElements;
using System;

namespace OverlayHeroes.Runtime
{

public class TarotMenu : Menu
{
    // replace this with card SOs
    //[SerializeField] List<Sprite> cardSprites = new List<Sprite>();
    [SerializeField] List<TarotCard> tarotCards = new List<TarotCard>();

    readonly List<TarotCard> equippedCards = new List<TarotCard>();
    readonly Dictionary<TarotCard, int> modifierSlots = new Dictionary<TarotCard, int>();
    VisualElement equippedContainer;
    ScrollView cardListContent;
    VisualElement cardList;
    Button cardListButton;
    Label itemNameText;
    IDisposable equippedSubscription;

    protected override void Start()
    {
        base.Start();
        m_root = ToolkitView.Mount(this, "TarotMenu").Q("root");
        ToolkitView.SetOpen(m_root.Q("drawer"), m_menuOpen);
        BindCloseButtons();
        equippedContainer = m_root.Q("equippedCards");
        cardList = m_root.Q("cardList");
        cardListContent = m_root.Q<ScrollView>("cardScroll");
        cardListContent.AddManipulator(new HorizontalDragScrollManipulator(cardListContent));
        cardListButton = m_root.Q<Button>("cardListButton");
        itemNameText = m_root.Q<Label>("itemName");
        cardListButton.clicked += ToggleCardList;
        InitializeMenu();
    }

    void InitializeMenu()
    {
        foreach (TarotCard s in tarotCards)
        {
            Button card = CreateCard(s, () => EquipCard(s));
            card.AddToClassList("collection-card");
            ConfigureCardInteraction(card, s);
            cardListContent.Add(card);
        }

        SetCardListOpen(false);

        equippedSubscription = RuntimeEvents.TarotCardEquipped.Subscribe(EquipCard);

        itemNameText.text = "";
    }

    private void OnDestroy()
    {
        equippedSubscription?.Dispose();
        foreach (int slot in modifierSlots.Values)
            m_GameManager?.TarotLoadout.Unequip(slot);
    }

    public override void ToggleMenu()
    {
        base.ToggleMenu();

        if (!m_menuOpen)
            SetCardListOpen(false);
    }

    public void ToggleCardList()
    {
        SetCardListOpen(!cardList.ClassListContains("is-open"));
    }

    void SetCardListOpen(bool open)
    {
        ToolkitView.SetOpen(cardList, open);
        ToolkitView.SetHierarchyPicking(cardList, open);
        cardList.SetEnabled(open);
        cardListButton.text = open ? "CARDS ▼" : "CARDS ▲";
    }

    public void EquipCard(TarotCard card)
    {
        if (card == null || equippedCards.Count >= 4 || equippedCards.Contains(card)) return;
        if (m_GameManager != null && card.modifiers?.Count > 0)
        {
            var loadout = m_GameManager.TarotLoadout;
            for (int slot = 0; slot < 4; slot++)
            {
                if (loadout.Get(slot) != null)
                    continue;
                loadout.Equip(slot, card.CreateDefinition());
                modifierSlots.Add(card, slot);
                break;
            }
        }
        equippedCards.Add(card);
        Button equipped = CreateCard(card, () => Unequip(card));
        equipped.AddToClassList("equipped-card");
        ConfigureCardInteraction(equipped, card);
        equippedContainer.Add(equipped);
    }

    public void UnequipCard(int index)
    {
        if (index >= 0 && index < equippedCards.Count)
            Unequip(equippedCards[index]);
    }

    public void ShowItemName(string itemName)
    {
        if (itemNameText != null)
            itemNameText.text = itemName;
    }

    Button CreateCard(TarotCard card, System.Action action)
    {
        Button button = new Button(action) { text = card.cardName };
        button.AddToClassList("tarot-card");
        ToolkitView.SetSprite(button, card.cardSprite);
        return button;
    }

    void Unequip(TarotCard card)
    {
        if (modifierSlots.Remove(card, out int slot))
            m_GameManager?.TarotLoadout.Unequip(slot);
        equippedCards.Remove(card);
        equippedContainer.Clear();
        foreach (TarotCard equipped in equippedCards)
        {
            Button button = CreateCard(equipped, () => Unequip(equipped));
            button.AddToClassList("equipped-card");
            ConfigureCardInteraction(button, equipped);
            equippedContainer.Add(button);
        }
    }

    void ConfigureCardInteraction(VisualElement element, TarotCard card)
    {
        element.RegisterCallback<PointerEnterEvent>(_ => ShowItemName(card.cardName));
        element.RegisterCallback<PointerLeaveEvent>(_ => ShowItemName(""));
        element.RegisterCallback<PointerUpEvent>(evt =>
        {
            if (evt.button == 1)
                RuntimeEvents.TarotCardInspect.Publish(card);
        });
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
