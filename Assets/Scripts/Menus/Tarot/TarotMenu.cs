using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UIElements;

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
    Button cardListButton;
    Label itemNameText;

    protected override void Start()
    {
        base.Start();
        m_root = ToolkitView.Mount(this, "TarotMenu").Q("root");
        ToolkitView.SetVisible(m_root, m_menuOpen);
        equippedContainer = m_root.Q("equippedCards");
        cardListContent = m_root.Q("cardList");
        cardListButton = m_root.Q<Button>("cardListButton");
        itemNameText = m_root.Q<Label>("itemName");
        cardListButton.clicked += ToggleCardList;
        m_root.Q<Button>("closeButton").clicked += ToggleMenu;
        InitializeMenu();
    }

    void InitializeMenu()
    {
        foreach (TarotCard s in tarotCards)
        {
            Button card = CreateCard(s, () => EquipCard(s));
            card.RegisterCallback<PointerEnterEvent>(_ => ShowItemName(s.cardName));
            card.RegisterCallback<PointerLeaveEvent>(_ => ShowItemName(""));
            card.RegisterCallback<PointerUpEvent>(evt => { if (evt.button == 1) EventBus.Publish(GameEvent.TarotCardInspect, s); });
            cardListContent.Add(card);
        }

        ToolkitView.SetVisible(cardListContent, false);
        ToolkitView.SetVisible(cardListButton, m_menuOpen);

        EventBus.Subscribe(GameEvent.TarotCardEquipped, EquipCard);

        itemNameText.text = "";
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe(GameEvent.TarotCardEquipped, EquipCard);
    }

    public override void ToggleMenu()
    {
        base.ToggleMenu();

        ToolkitView.SetVisible(cardListButton, m_menuOpen);
        if (!m_menuOpen)
            ToolkitView.SetVisible(cardListContent, false);
    }

    public void ToggleCardList()
    {
        ToolkitView.SetVisible(cardListContent, cardListContent.ClassListContains("is-hidden"));
    }

    public void EquipCard(object parameter)
    {
        TarotCard card = parameter as TarotCard;
        if (card == null && parameter is TarotCardListItem item) card = item.tarotCard;
        if (card == null || equippedCards.Count >= 3 || equippedCards.Contains(card)) return;
        equippedCards.Add(card);
        equippedContainer.Add(CreateCard(card, () => Unequip(card)));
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
        button.AddToClassList("card");
        ToolkitView.SetSprite(button, card.cardSprite);
        return button;
    }

    void Unequip(TarotCard card)
    {
        equippedCards.Remove(card);
        equippedContainer.Clear();
        foreach (TarotCard equipped in equippedCards)
            equippedContainer.Add(CreateCard(equipped, () => Unequip(equipped)));
    }
}
}
