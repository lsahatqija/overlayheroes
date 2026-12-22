using System;
using System.Collections.Generic;
using OverlayHeroes.Core;

namespace OverlayHeroes.Dialogue
{
    public readonly struct LocalizedText
    {
        public LocalizedText(string key, string englishFallback = "")
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("A localization key is required.", nameof(key));
            Key = key;
            EnglishFallback = englishFallback ?? string.Empty;
        }
        public string Key { get; }
        public string EnglishFallback { get; }
    }

    public readonly struct DialogueLine<TPortrait>
    {
        public DialogueLine(LocalizedText speaker, LocalizedText text, TPortrait portrait, bool isRight)
        { Speaker = speaker; Text = text; Portrait = portrait; IsRight = isRight; }
        public LocalizedText Speaker { get; }
        public LocalizedText Text { get; }
        public TPortrait Portrait { get; }
        public bool IsRight { get; }
    }

    public sealed class DialogueCoordinator<TPortrait>
    {
        private readonly Queue<(DialogueLine<TPortrait> Line, Action OnShown)> queue =
            new Queue<(DialogueLine<TPortrait>, Action)>();
        private readonly Action<bool> setPaused;

        public DialogueCoordinator(Action<bool> setPaused) =>
            this.setPaused = setPaused ?? throw new ArgumentNullException(nameof(setPaused));

        public Signal<DialogueLine<TPortrait>?> CurrentChanged { get; } = new Signal<DialogueLine<TPortrait>?>();
        public DialogueLine<TPortrait>? Current { get; private set; }
        public bool IsActive => Current.HasValue;

        public void Enqueue(DialogueLine<TPortrait> line)
        {
            queue.Enqueue((line, null));
            if (!Current.HasValue) ShowNext();
        }

        public void EnqueueRange(IReadOnlyList<DialogueLine<TPortrait>> lines, Action onFirstLineShown = null)
        {
            for (int i = 0; i < lines.Count; i++)
                queue.Enqueue((lines[i], i == 0 ? onFirstLineShown : null));
            if (queue.Count > 0 && !Current.HasValue)
                ShowNext();
        }

        public void Advance()
        {
            if (Current.HasValue) ShowNext();
        }

        public void Skip()
        {
            queue.Clear();
            Current = null;
            setPaused(false);
            CurrentChanged.Publish(null);
        }

        public static T Select<T>(IReadOnlyList<T> candidates, Func<T, bool> isEligible, float randomUnit)
        {
            if (candidates == null) throw new ArgumentNullException(nameof(candidates));
            if (isEligible == null) throw new ArgumentNullException(nameof(isEligible));
            var eligible = new List<T>();
            foreach (T candidate in candidates) if (isEligible(candidate)) eligible.Add(candidate);
            if (eligible.Count == 0) return default;
            int index = Math.Min(eligible.Count - 1, (int)(Math.Max(0f, Math.Min(.999999f, randomUnit)) * eligible.Count));
            return eligible[index];
        }

        private void ShowNext()
        {
            if (queue.Count == 0)
            {
                Current = null;
                setPaused(false);
                CurrentChanged.Publish(null);
                return;
            }
            var (line, onShown) = queue.Dequeue();
            Current = line;
            setPaused(true);
            onShown?.Invoke();
            CurrentChanged.Publish(Current);
        }
    }
}
