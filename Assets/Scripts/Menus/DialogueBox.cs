using System;
using OverlayHeroes.Dialogue;
using Sisus.Init;
using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;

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
        VisualElement rightDialoguePortraitFrame;
        VisualElement leftDialoguePortraitFrame;
        Label talkerName;
        Label dialogueText;
        Coroutine autoAdvance;

        protected override void Init(DialogueCoordinatorService coordinator) => this.coordinator = coordinator;

        void Start()
        {
            root = ToolkitView.Mount(this, "Dialogue", 40f).Q("root");
            rightDialoguePortrait = root.Q("rightPortrait");
            leftDialoguePortrait = root.Q("leftPortrait");
            rightDialoguePortraitFrame = root.Q("rightPortraitFrame");
            leftDialoguePortraitFrame = root.Q("leftPortraitFrame");
            talkerName = root.Q<Label>("speaker");
            dialogueText = root.Q<Label>("dialogueText");
            root.RegisterCallback<PointerUpEvent>(OnPointerUp);
            currentChangedSubscription = coordinator.Queue.CurrentChanged.Subscribe(Display);
            Display(coordinator.Queue.Current);
        }

        void OnDestroy()
        {
            currentChangedSubscription?.Dispose();
            if (autoAdvance != null) StopCoroutine(autoAdvance);
        }

        public void Advance() => coordinator.Queue.Advance();
        public void Skip() => coordinator.Queue.Skip();
        void OnPointerUp(PointerUpEvent eventData)
        {
            if (eventData.button == 1) Skip();
            else Advance();
        }

        void Display(DialogueLine<Sprite>? line)
        {
            if (autoAdvance != null) StopCoroutine(autoAdvance);
            ToolkitView.SetOpen(root, line.HasValue);
            ToolkitView.SetHierarchyPicking(root, line.HasValue);
            if (!line.HasValue) return;

            DialogueLine<Sprite> value = line.Value;
            ToolkitView.SetVisible(rightDialoguePortraitFrame, value.IsRight);
            ToolkitView.SetVisible(leftDialoguePortraitFrame, !value.IsRight);
            ToolkitView.SetSprite(rightDialoguePortrait, value.Portrait);
            ToolkitView.SetSprite(leftDialoguePortrait, value.Portrait);
            dialogueText.text = Resolve(value.Text);
            talkerName.text = Resolve(value.Speaker);
            EncounterLog.Dialogue(talkerName.text, dialogueText.text);
            autoAdvance = StartCoroutine(AutoAdvance());
        }

        IEnumerator AutoAdvance()
        {
            yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(5f, 7f));
            Advance();
        }

        string Resolve(LocalizedText text) => localization == null ? text.EnglishFallback : localization.Resolve(text);
    }
}
