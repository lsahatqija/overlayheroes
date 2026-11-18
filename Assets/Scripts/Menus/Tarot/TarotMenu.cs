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
    VisualElement equippedContainer;
    VisualElement cardListContent;
    VisualElement cardList;
    Button cardListButton;
    Label itemNameText;
    IDisposable equippedSubscription;

    protected override void Start()
    {
        base.Start();
        m_root = ToolkitView.Mount(this, "TarotMenu").Q("root");
        ToolkitView.SetDrawerOpen(m_root.Q("drawer"), m_menuOpen);
        equippedContainer = m_root.Q("equippedCards");
        cardList = m_root.Q("cardList");
        cardListContent = m_root.Q("cardScroll");
        cardListButton = m_root.Q<Button>("cardListButton");
        itemNameText = m_root.Q<Label>("itemName");
        cardListButton.clicked += ToggleCardList;
        m_root.Q<Button>("toggleButton").clicked += ToggleMenu;
        InitializeMenu();
    }

    void InitializeMenu()
    {
        foreach (TarotCard s in tarotCards)
        {
            Button card = CreateCard(s, () => EquipCard(s));
            card.AddToClassList("collection-card");
            card.RegisterCallback<PointerEnterEvent>(_ => ShowItemName(s.cardName));
            card.RegisterCallback<PointerLeaveEvent>(_ => ShowItemName(""));
            card.RegisterCallback<PointerUpEvent>(evt => { if (evt.button == 1) RuntimeEvents.TarotCardInspect.Publish(s); });
            cardListContent.Add(card);
        }

        SetCardListOpen(false);

        equippedSubscription = RuntimeEvents.TarotCardEquipped.Subscribe(EquipCard);

        itemNameText.text = "";
    }

    private void OnDestroy()
    {
        equippedSubscription?.Dispose();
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
        equippedCards.Add(card);
        Button equipped = CreateCard(card, () => Unequip(card));
        equipped.AddToClassList("equipped-card");
        equippedContainer.Add(equipped);
    }

    public void UnequipCard(int index)
    {
        // TODO: Later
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
        equippedCards.Remove(card);
        equippedContainer.Clear();
        foreach (TarotCard equipped in equippedCards)
        {
            Button button = CreateCard(equipped, () => Unequip(equipped));
            button.AddToClassList("equipped-card");
            equippedContainer.Add(button);
        }
    }
}
}
