using System;
using OverlayHeroes.Dialogue;
using Sisus.Init;
using TMPro;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    public sealed class DialogueBox : MonoBehaviour<DialogueCoordinatorService>, UnityEngine.EventSystems.IPointerClickHandler
    {
        DialogueCoordinatorService coordinator;
        IDisposable currentChangedSubscription;

        [SerializeField] GameObject dialogueBox;
        [SerializeField] UnityEngine.UI.Image rightDialoguePortrait;
        [SerializeField] UnityEngine.UI.Image leftDialoguePortrait;
        [SerializeField] TextMeshProUGUI talkerName;
        [SerializeField] TextMeshProUGUI dialogueText;
        [SerializeField] EnglishLocalizationCatalog localization;

        protected override void Init(DialogueCoordinatorService coordinator) => this.coordinator = coordinator;

        void Start()
        {
            currentChangedSubscription = coordinator.Queue.CurrentChanged.Subscribe(Display);
            dialogueBox.SetActive(false);
            Display(coordinator.Queue.Current);
        }

        void OnDestroy() => currentChangedSubscription?.Dispose();

        public void Advance() => coordinator.Queue.Advance();
        public void Skip() => coordinator.Queue.Skip();
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (eventData.button == UnityEngine.EventSystems.PointerEventData.InputButton.Right) Skip();
            else Advance();
        }

        void Display(DialogueLine<Sprite>? line)
        {
            dialogueBox.SetActive(line.HasValue);
            if (!line.HasValue) return;

            DialogueLine<Sprite> value = line.Value;
            rightDialoguePortrait.transform.parent.gameObject.SetActive(value.IsRight);
            leftDialoguePortrait.transform.parent.gameObject.SetActive(!value.IsRight);
            rightDialoguePortrait.sprite = leftDialoguePortrait.sprite = value.Portrait;
            dialogueText.SetText(Resolve(value.Text));
            talkerName.SetText(Resolve(value.Speaker));
        }

        string Resolve(LocalizedText text) => localization == null ? text.EnglishFallback : localization.Resolve(text);
    }
}
