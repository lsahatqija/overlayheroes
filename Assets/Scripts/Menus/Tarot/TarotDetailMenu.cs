using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{

public class TarotDetailMenu : Menu
{
    VisualElement cardImage;
    VisualElement detailBook;
    Label cardNameText;
    Label cardSubtitleText;
    Label cardDescriptionText;
    Label cardFlavorText;

    protected override void Start()
    {
        base.Start();
        m_root = ToolkitView.Mount(this, "TarotDetail", 50f).Q("root");
        detailBook = m_root.Q("detailBook");
        cardImage = m_root.Q("cardImage");
        cardNameText = m_root.Q<Label>("cardName");
        cardSubtitleText = m_root.Q<Label>("cardSubtitle");
        cardDescriptionText = m_root.Q<Label>("cardDescription");
        cardFlavorText = m_root.Q<Label>("cardFlavor");
        m_root.Q<Button>("closeButton").clicked += ToggleMenu;
        EventBus.Subscribe(GameEvent.TarotCardInspect, OpenCard);
        ToolkitView.SetOpen(m_root, false);
        ToolkitView.SetHierarchyPicking(detailBook, false);
        m_root.pickingMode = PickingMode.Ignore;
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe(GameEvent.TarotCardInspect, OpenCard);
    }

    public void OpenCard(object parameter)
    {
        TarotCard card = parameter as TarotCard;
        if (card == null) return;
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

    public override void ToggleMenu()
    {
        base.ToggleMenu();
        ToolkitView.SetHierarchyPicking(detailBook, m_menuOpen);
        m_root.pickingMode = PickingMode.Ignore;
    }

}
}
