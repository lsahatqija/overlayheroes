using UnityEngine;
using UnityEngine.UIElements;
using System;
using OverlayHeroes.Loadouts;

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
    IDisposable inspectSubscription;
    TarotCard inspectedCard;
    SavedTarotLoadout loadout;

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
        inspectSubscription = RuntimeEvents.TarotCardInspect.Subscribe(OpenCard);
        loadout = m_GameManager?.EquippedTarot;
        if (loadout != null)
            loadout.Changed += RefreshProgress;
        ToolkitView.SetOpen(m_root, false);
        ToolkitView.SetHierarchyPicking(detailBook, false);
        m_root.pickingMode = PickingMode.Ignore;
    }

    private void OnDestroy()
    {
        inspectSubscription?.Dispose();
        if (loadout != null)
            loadout.Changed -= RefreshProgress;
    }

    public void OpenCard(TarotCard card)
    {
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
        inspectedCard = card;
        RefreshProgress();
        if (cardFlavorText != null) cardFlavorText.text = card.cardFlavorText;
    }

    private void RefreshProgress()
    {
        if (inspectedCard == null || cardDescriptionText == null)
            return;

        cardDescriptionText.text = inspectedCard.cardDescription;
        bool isDeath = inspectedCard.cardId == GameManager.DeathId;
        TarotDefinition definition = inspectedCard.cardId switch
        {
            GameManager.FoolId => m_GameManager?.Fool,
            GameManager.DeathId => m_GameManager?.Death,
            _ => null
        };
        if (definition == null || !m_GameManager.TarotCollection.TryLoad(out TarotCollectionSave collection))
            return;

        TarotCardProgress progress = TarotCollectionStore.FindCard(collection, definition.Id);
        int rank = progress?.rank ?? 0;
        if (rank == 0)
        {
            long unlockCount = TarotCollectionStore.GetCount(progress, definition.Unlock, unlocking: true);
            cardDescriptionText.text += isDeath
                ? $"\nLocked ? Defeat Undead enemies ({unlockCount:N0}/{definition.Unlock.Count:N0})."
                : "\nLocked ? Clear your first combat wave.";
            return;
        }

        if (rank > definition.RankCount)
            return;

        TarotRankDefinition effect = definition.GetRank(rank);
        cardDescriptionText.text = isDeath
            ? $"Rank {rank} ? After the first enemy dies, remaining enemies deal {(1f - effect.Magnitude) * 100f:0.#}% less damage for the rest of the wave."
            : $"Rank {rank} ? +{effect.Effect.Modifiers[0].Value * 100f:0.#} percentage points of Dodge Chance for all heroes.";
        if (rank == definition.RankCount)
            return;

        TarotMilestone next = definition.GetRank(rank + 1).Milestone;
        long count = TarotCollectionStore.GetCount(progress, next);
        string objective = isDeath ? "Defeat Undead enemies" : "Dodge enemy hits";
        cardDescriptionText.text += $"\nNext rank ? {objective} ({count:N0}/{next.Count:N0}).";
    }

    public override void ToggleMenu()
    {
        base.ToggleMenu();
        ToolkitView.SetHierarchyPicking(detailBook, m_menuOpen);
        m_root.pickingMode = PickingMode.Ignore;
    }

}
}
