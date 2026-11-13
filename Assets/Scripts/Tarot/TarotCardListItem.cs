using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OverlayHeroes.Runtime
{

public class TarotCardListItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] Image cardImage;
    //public Sprite cardSprite { get; private set; }
    public TarotCard tarotCard;

    TarotMenu tarotMenu;

    public void InjectMenu(TarotMenu menu)
    {
        tarotMenu = menu;
    }

    public void AssignCard(TarotCard assignedCard)
    {
        tarotCard = assignedCard;
        cardImage.sprite = tarotCard.cardSprite;
        cardImage.color = Color.grey;
    }

    public void AttemptEquip()
    {
        EventBus.Publish(GameEvent.TarotCardEquipped, this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        cardImage.color = Color.white;
        if (tarotMenu)
            tarotMenu.ShowItemName(tarotCard.cardName);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        cardImage.color = Color.grey;
        if (tarotMenu)
            tarotMenu.ShowItemName("");
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (tarotCard == null)
            return;
        Logging.Instance.Log($"Clicked on {tarotCard.cardName} with button {eventData.button}");
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            EventBus.Publish(GameEvent.TarotCardInspect, tarotCard);
        }
    }

}
}
