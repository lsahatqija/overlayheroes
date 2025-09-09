using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;

public class TarotMenu : Menu
{
    // replace this with card SOs
    [SerializeField] List<Sprite> cardSprites = new List<Sprite>();

    [SerializeField] List<TarotCardHolder> m_CardSlots;

    [SerializeField] GameObject cardListContent;
    [SerializeField] GameObject cardListButton;
    [SerializeField] GameObject cardListItemPrefab;
    [SerializeField] Transform cardListItemContainer;

    protected override void Start()
    {
        base.Start();

        InitializeMenu();
    }

    void InitializeMenu()
    {
        foreach (Sprite s in cardSprites)
        {
            GameObject go = Instantiate(cardListItemPrefab, cardListItemContainer);
            go.TryGetComponent(out TarotCardListItem item);
            if (item)
                item.AssignCard(s);
        }

        cardListContent.SetActive(false);
        cardListButton.SetActive(m_menuOpen);

        EventBus.Subscribe(GameEvent.TarotCardEquipped, EquipCard);
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe(GameEvent.TarotCardEquipped, EquipCard);
    }

    public override void ToggleMenu()
    {
        base.ToggleMenu();

        cardListButton.SetActive(m_menuOpen);
        if (!m_menuOpen)
            cardListContent.SetActive(false);
    }

    public void ToggleCardList()
    {
        cardListContent.SetActive(!cardListContent.activeInHierarchy);
    }

    public void EquipCard(object parameter)
    {
        int freeCardIndex = 0;
        for (int i = 0; i < m_CardSlots.Count; i++)
        {
            if (m_CardSlots[i].isEmpty)
            {
                freeCardIndex = i;
                TarotCardListItem cardItem = (TarotCardListItem)parameter;

                m_CardSlots[freeCardIndex].EquipCard(cardItem.cardSprite);

                break;
            }
        }

        //TarotCardListItem card = (TarotCardListItem)parameter;

        //m_CardSlots[freeCardIndex].EquipCard(card.cardSprite);
    }

    public void UnequipCard(int index)
    {
        // TODO: Later
    }
}
