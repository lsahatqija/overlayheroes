using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TarotCardHolder : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    // TODO
    // This class will manage the equipping and uneqipping of tarot cards on the tarot menu
    // In this prototype, we will just display the card in the holder when equipped
    // Later, we will activate the card's effects through SOs and the EventBus system

    [SerializeField] Image cardImage;
    public bool isEmpty { get { return tarotCard == null; } }

    public TarotCard tarotCard;

    float defaultScale;
    float increasedScaleRate = 1.075f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        cardImage.sprite = null;
        cardImage.enabled = false;
        defaultScale = transform.localScale.x;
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
        cardImage.sprite = null;
        cardImage.enabled = false;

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
}
