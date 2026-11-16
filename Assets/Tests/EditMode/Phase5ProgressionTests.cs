using System.Collections.Generic;
using NUnit.Framework;
using OverlayHeroes.Progression;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class Phase5ProgressionTests
    {
        [Test]
        public void ProgressesAcrossEveryBoundaryWithoutTime()
        {
            var progression = new CampaignProgression(new List<IReadOnlyList<int>>
            {
                new List<int> { 2, 1 }, new List<int> { 1 }
            });

            Assert.That(progression.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.OrdinaryWave));
            Assert.That(progression.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.BossWave));
            Assert.That(progression.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.LevelCompleted));
            Assert.That(progression.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.BossWave));
            Assert.That(progression.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.ZoneCompleted));
            Assert.That(progression.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.BossWave));
            Assert.That(progression.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.CycleCompleted));
            Assert.That(progression.Campaign.Cycle, Is.EqualTo(1));
            Assert.That(progression.Campaign.CompletedLevels, Is.EqualTo(3));
            Assert.That(progression.Encounter.Zone, Is.Zero);
            Assert.That(progression.Encounter.Phase, Is.EqualTo(EncounterPhase.OrdinaryWave));
        }

        [Test]
        public void EssenceSpendIsAtomicAndCannotOverdraw()
        {
            var wallet = new EssenceWallet(100);
            Assert.That(wallet.TrySpend(60), Is.True);
            Assert.That(wallet.TrySpend(41), Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(40));
        }

        [Test]
        public void SaveDtoIsVersionedAndSeparatesCampaignFromEncounter()
        {
            var progression = new CampaignProgression(new List<IReadOnlyList<int>> { new List<int> { 1 } });
            progression.CompleteEncounter();
            CampaignSaveDto save = CampaignSaveData.Capture(progression, new EssenceWallet(25));
            Assert.That(save.version, Is.EqualTo(CampaignSaveDto.CurrentVersion));
            Assert.That(save.phase, Is.EqualTo(EncounterPhase.BossWave));
            Assert.That(save.essence, Is.EqualTo(25));
            Assert.DoesNotThrow(() => CampaignSaveData.ValidateVersion(save));
        }

        [Test]
        public void NgPlusScalingSaturatesBeforeOverflow()
        {
            Assert.That(NewGamePlusScaling.Scale(100, 2), Is.EqualTo(156));
            Assert.That(NewGamePlusScaling.Scale(long.MaxValue / 2, 100), Is.EqualTo(long.MaxValue));
        }
    }
}
