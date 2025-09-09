using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class TarotCardListItem : MonoBehaviour
{
    [SerializeField] Image cardImage;
    public Sprite cardSprite { get; private set; }

    public void AssignCard(Sprite sprite)
    {
        cardSprite = sprite;
        cardImage.sprite = sprite;
    }

    public void AttemptEquip()
    {
        EventBus.Publish(GameEvent.TarotCardEquipped, this);
    }
}
