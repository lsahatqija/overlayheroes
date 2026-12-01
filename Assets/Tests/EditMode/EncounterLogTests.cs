using System.Collections;
using System.Reflection;
using NUnit.Framework;
using OverlayHeroes.Runtime;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class EncounterLogTests
    {
        const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(StatusEffectType.Poison, "Poisoned")]
        [TestCase(StatusEffectType.Curse, "Cursed")]
        [TestCase(StatusEffectType.Freeze, "Frozen")]
        [TestCase(StatusEffectType.Bleed, "Wounded (Bleeding)")]
        public void ActivationSignalAlsoWritesAnUnfilteredLogEntry(StatusEffectType effectType, string status)
        {
            var log = typeof(Hero).Assembly.GetType("OverlayHeroes.Runtime.EncounterLog", throwOnError: true);
            var entries = (IList)log.GetProperty("Entries", Static).GetValue(null);
            var effect = new StatusEffectInfo(null, null, effectType, 1f, 1f, 1f, 100f);
            bool raised = false;
            using var subscription = CombatEvents.StatusActivated.Subscribe(activated => raised = activated == effect);
            try
            {
                log.GetMethod("Begin", Static).Invoke(null, null);
                CombatEvents.StatusActivated.Publish(effect);

                Assert.That(raised, Is.True);
                Assert.That(entries.Count, Is.EqualTo(2));
                object entry = entries[1];
                Assert.That(entry.GetType().GetField("Detail", Instance).GetValue(entry), Is.False);
                Assert.That(entry.GetType().GetMethod("Render", Instance).Invoke(entry, null),
                    Does.EndWith($"has become {status}."));
            }
            finally
            {
                log.GetMethod("Reset", Static).Invoke(null, null);
            }
        }

        [Test]
        public void KeepsNewestThousandEntriesAndStartsFreshOnRetry()
        {
            var log = typeof(Hero).Assembly.GetType("OverlayHeroes.Runtime.EncounterLog", throwOnError: true);
            var begin = log.GetMethod("Begin", Static);
            var dialogue = log.GetMethod("Dialogue", Static);
            var entries = (IList)log.GetProperty("Entries", Static).GetValue(null);
            try
            {
                begin.Invoke(null, null);
                for (int i = 0; i < 1001; i++)
                    dialogue.Invoke(null, new object[] { "Narrator", $"Line {i}" });

                var message = entries[0].GetType().GetField("Message", Instance);
                Assert.That(entries.Count, Is.EqualTo(1000));
                Assert.That(message.GetValue(entries[0]), Is.EqualTo("Line 1"));
                Assert.That(message.GetValue(entries[999]), Is.EqualTo("Line 1000"));
                Assert.That(log.GetProperty("Omitted", Static).GetValue(null), Is.True);

                log.GetMethod("End", Static).Invoke(null, new object[] { "The party was defeated." });
                dialogue.Invoke(null, new object[] { "Narrator", "After defeat" });
                Assert.That(message.GetValue(entries[999]), Is.EqualTo("The party was defeated."));

                begin.Invoke(null, null);
                Assert.That(entries.Count, Is.EqualTo(1));
                Assert.That(log.GetProperty("Omitted", Static).GetValue(null), Is.False);
            }
            finally
            {
                log.GetMethod("Reset", Static).Invoke(null, null);
            }
        }
    }
}
