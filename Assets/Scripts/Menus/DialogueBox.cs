using System;
using OverlayHeroes.Dialogue;
using Sisus.Init;
using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{
    public sealed class DialogueBox : MonoBehaviour<DialogueCoordinatorService>
    {
        DialogueCoordinatorService coordinator;
        IDisposable currentChangedSubscription;

        [SerializeField] EnglishLocalizationCatalog localization;
        VisualElement root;
        VisualElement rightDialoguePortrait;
        VisualElement leftDialoguePortrait;
        Label talkerName;
        Label dialogueText;

        protected override void Init(DialogueCoordinatorService coordinator) => this.coordinator = coordinator;

        void Start()
        {
            root = ToolkitView.Mount(this, "Dialogue").Q("root");
            rightDialoguePortrait = root.Q("rightPortrait");
            leftDialoguePortrait = root.Q("leftPortrait");
            talkerName = root.Q<Label>("speaker");
            dialogueText = root.Q<Label>("dialogueText");
            root.RegisterCallback<PointerUpEvent>(OnPointerUp);
            currentChangedSubscription = coordinator.Queue.CurrentChanged.Subscribe(Display);
            Display(coordinator.Queue.Current);
        }

        void OnDestroy() => currentChangedSubscription?.Dispose();

        public void Advance() => coordinator.Queue.Advance();
        public void Skip() => coordinator.Queue.Skip();
        void OnPointerUp(PointerUpEvent eventData)
        {
            if (eventData.button == 1) Skip();
            else Advance();
        }

        void Display(DialogueLine<Sprite>? line)
        {
            ToolkitView.SetVisible(root, line.HasValue);
            if (!line.HasValue) return;

            DialogueLine<Sprite> value = line.Value;
            ToolkitView.SetVisible(rightDialoguePortrait, value.IsRight);
            ToolkitView.SetVisible(leftDialoguePortrait, !value.IsRight);
            ToolkitView.SetSprite(rightDialoguePortrait, value.Portrait);
            ToolkitView.SetSprite(leftDialoguePortrait, value.Portrait);
            dialogueText.text = Resolve(value.Text);
            talkerName.text = Resolve(value.Speaker);
        }

        string Resolve(LocalizedText text) => localization == null ? text.EnglishFallback : localization.Resolve(text);
    }
}
