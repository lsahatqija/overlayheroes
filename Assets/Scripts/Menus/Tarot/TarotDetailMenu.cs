using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{

public class TarotDetailMenu : Menu
{
    VisualElement cardImage;
    Label cardNameText;
    Label cardSubtitleText;
    Label cardDescriptionText;
    Label cardFlavorText;

    protected override void Start()
    {
        base.Start();
        m_root = ToolkitView.Mount(this, "TarotDetail").Q("root");
        cardImage = m_root.Q("cardImage");
        cardNameText = m_root.Q<Label>("cardName");
        cardSubtitleText = m_root.Q<Label>("cardSubtitle");
        cardDescriptionText = m_root.Q<Label>("cardDescription");
        cardFlavorText = m_root.Q<Label>("cardFlavor");
        m_root.Q<Button>("closeButton").clicked += ToggleMenu;
        EventBus.Subscribe(GameEvent.TarotCardInspect, OpenCard);
        ToolkitView.SetVisible(m_root, false);
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe(GameEvent.TarotCardInspect, OpenCard);
    }

    public void OpenCard(object parameter)
    {
        ToolkitView.SetVisible(m_root, true);
        TarotCard card = parameter as TarotCard;
        Logging.Instance.Log($"Inspecting card: {card.cardName}", LoggingLevel.Verbose);

        SetCardInfo(card);
        if (!m_menuOpen)
            ToggleMenu();
    }

    public void SetCardInfo(TarotCard card)
    {
        if (card != null) ToolkitView.SetSprite(cardImage, card.cardSprite);
        if (cardNameText != null) cardNameText.text = card.cardName;
        if (cardSubtitleText != null) cardSubtitleText.text = card.cardSubtitle;
        if (cardDescriptionText != null) cardDescriptionText.text = card.cardDescription;
        if (cardFlavorText != null) cardFlavorText.text = card.cardFlavorText;
    }

}
}
