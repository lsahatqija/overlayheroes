using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OverlayHeroes.Runtime
{

public class TarotCardHolder : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    // TODO
    // This class will manage the equipping and uneqipping of tarot cards on the tarot menu
    // In this prototype, we will just display the card in the holder when equipped
    // Later, we will activate the card's effects through SOs and the EventBus system

    [SerializeField] Image cardImage;
    Sprite defaultImage;
    public bool isEmpty { get { return tarotCard == null; } }

    public TarotCard tarotCard;

    float defaultScale;
    float increasedScaleRate = 1.075f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //cardImage.sprite = null;
        //cardImage.enabled = false;
        defaultScale = transform.localScale.x;
        defaultImage = cardImage.sprite;
    }

    public void EquipCard(TarotCard equippedCard)
    {
        tarotCard = equippedCard;
        cardImage.enabled = true;
        cardImage.sprite = tarotCard.cardSprite;

        // TODO : Activate card effects here
        tarotCard.ApplyEffect(gameObject);
    }

    public void UnequipCard()
    {
        if (tarotCard == null)
            return;
        cardImage.sprite = defaultImage;
        //cardImage.enabled = false;

        // TODO : Deactivate card effects here
        tarotCard.RemoveEffect(gameObject);
        tarotCard = null;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isEmpty)
            transform.localScale = Vector3.one * defaultScale * increasedScaleRate;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        transform.localScale = Vector3.one * defaultScale;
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
