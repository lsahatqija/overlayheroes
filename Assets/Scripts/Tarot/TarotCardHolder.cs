using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class TarotCardHolder : MonoBehaviour
{
    // TODO
    // This class will manage the equipping and uneqipping of tarot cards on the tarot menu
    // In this prototype, we will just display the card in the holder when equipped
    // Later, we will activate the card's effects through SOs and the EventBus system

    [SerializeField] Image cardImage;
    public bool isEmpty { get { return cardImage.sprite == null; } }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        cardImage.sprite = null;
        cardImage.enabled = false;
    }

    public void EquipCard(Sprite cardSprite)
    {
        cardImage.sprite = cardSprite;
        cardImage.enabled = true;

        // TODO : Activate card effects here
    }

    public void UnequipCard()
    {
        cardImage.sprite = null;
        cardImage.enabled = false;

        // TODO : Deactivate card effects here
    }
}
