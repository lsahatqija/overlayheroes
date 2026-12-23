using System.Collections.Generic;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    internal sealed class QuipPlayback
    {
        readonly Dictionary<(DialogueSpeaker, QuipTrigger), List<QuipDialogue>> catalog = new();
        readonly Dictionary<QuipDialogue, (double Time, long Wave)> lastPlayed = new();
        long completedWaves;

        internal QuipPlayback()
        {
            foreach (QuipDialogue quip in Resources.LoadAll<QuipDialogue>(QuipDialogue.ResourcesPath))
            {
                if (quip.Actor == DialogueSpeaker.None || string.IsNullOrWhiteSpace(quip.Text))
                    continue;

                var key = (quip.Actor, quip.Trigger);
                if (!catalog.TryGetValue(key, out var lines))
                    catalog.Add(key, lines = new List<QuipDialogue>());
                lines.Add(quip);
            }
        }

        internal void CompleteWave() => completedWaves++;

        internal bool TryPlay(Hero hero, QuipTrigger trigger, float actorGap)
        {
            if (!hero.CanPlayStandaloneQuip(actorGap) ||
                !catalog.TryGetValue(((DialogueSpeaker)(int)hero.GetHeroData().HeroClass, trigger), out var lines))
                return false;

            double now = Time.unscaledTimeAsDouble;
            QuipDialogue selected = null;
            int eligibleCount = 0;
            foreach (QuipDialogue line in lines)
            {
                if (line.Chance <= 0f)
                    continue;
                if (lastPlayed.TryGetValue(line, out var previous) &&
                    (line.Cooldown == QuipCooldown.Waves
                        ? completedWaves - previous.Wave < Mathf.Max(1, line.CooldownWaves)
                        : now - previous.Time < line.CooldownSeconds))
                    continue;

                if (Random.Range(0, ++eligibleCount) == 0)
                    selected = line;
            }

            if (selected == null || (selected.Chance < 1f && Random.value >= selected.Chance) ||
                !hero.ShowQuip(selected.Text))
                return false;

            lastPlayed[selected] = (now, completedWaves);
            return true;
        }
    }
}
