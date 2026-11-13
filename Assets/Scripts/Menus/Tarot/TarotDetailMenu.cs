using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

public class TarotDetailMenu : Menu
{
    [SerializeField] Image cardImage;
    [SerializeField] TextMeshProUGUI cardNameText;
    [SerializeField] TextMeshProUGUI cardSubtitleText;
    [SerializeField] TextMeshProUGUI cardDescriptionText;
    [SerializeField] TextMeshProUGUI cardFlavorText;

    [SerializeField] List<GameObject> m_panels;

    protected override void Start()
    {
        base.Start();

        EventBus.Subscribe(GameEvent.TarotCardInspect, OpenCard);
        TogglePanels(false);
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe(GameEvent.TarotCardInspect, OpenCard);
    }

    public void OpenCard(object parameter)
    {
        TogglePanels(true);
        TarotCard card = parameter as TarotCard;
        Logging.Instance.Log($"Inspecting card: {card.cardName}", LoggingLevel.Verbose);

        SetCardInfo(card);
        if (!m_menuOpen)
            ToggleMenu();
    }

    public void SetCardInfo(TarotCard card)
    {
        if (card != null) cardImage.sprite = card.cardSprite;
        if (cardNameText != null) cardNameText.text = card.cardName;
        if (cardSubtitleText != null) cardSubtitleText.text = card.cardSubtitle;
        if (cardDescriptionText != null) cardDescriptionText.text = card.cardDescription;
        if (cardFlavorText != null) cardFlavorText.text = card.cardFlavorText;
    }

    void TogglePanels(bool show)
    {
        foreach (var panel in m_panels)
        {
            panel.SetActive(show);
        }
    }
}
}
