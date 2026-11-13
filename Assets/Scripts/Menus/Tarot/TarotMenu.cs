using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Rendering;

namespace OverlayHeroes.Runtime
{

public class TarotMenu : Menu
{
    // replace this with card SOs
    //[SerializeField] List<Sprite> cardSprites = new List<Sprite>();
    [SerializeField] List<TarotCard> tarotCards = new List<TarotCard>();

    [SerializeField] List<TarotCardHolder> m_CardSlots;

    [SerializeField] GameObject cardListContent;
    [SerializeField] GameObject cardListButton;
    [SerializeField] GameObject cardListItemPrefab;
    [SerializeField] Transform cardListItemContainer;

    [SerializeField] TextMeshProUGUI itemNameText;

    protected override void Start()
    {
        base.Start();

        InitializeMenu();
    }

    void InitializeMenu()
    {
        foreach (TarotCard s in tarotCards)
        {
            GameObject go = Instantiate(cardListItemPrefab, cardListItemContainer);
            go.TryGetComponent(out TarotCardListItem item);
            if (item)
            {
                item.InjectMenu(this);
                item.AssignCard(s);
            }
        }

        cardListContent.SetActive(false);
        cardListButton.SetActive(m_menuOpen);

        EventBus.Subscribe(GameEvent.TarotCardEquipped, EquipCard);

        itemNameText.SetText("");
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

                m_CardSlots[freeCardIndex].EquipCard(cardItem.tarotCard);

                break;
            }
        }
    }

    public void UnequipCard(int index)
    {
        // TODO: Later
    }

    public void ShowItemName(string itemName)
    {
        if (itemNameText != null)
            itemNameText.SetText(itemName);
    }
}
}
