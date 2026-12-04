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

            ProgressionResult opening = progression.CompleteEncounter();
            Assert.That(opening.Step, Is.EqualTo(ProgressionStep.OrdinaryWave));
            Assert.That(progression.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.BossWave));
            Assert.That(progression.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.LevelCompleted));
            Assert.That(progression.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.BossWave));
            Assert.That(progression.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.ZoneCompleted));
            Assert.That(progression.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.BossWave));
            ProgressionResult cycle = progression.CompleteEncounter();
            Assert.That(cycle.Step, Is.EqualTo(ProgressionStep.CycleCompleted));
            Assert.That(progression.Campaign.Cycle, Is.EqualTo(1));
            Assert.That(progression.Campaign.CompletedLevels, Is.EqualTo(3));
            Assert.That(progression.Encounter.Zone, Is.Zero);
            Assert.That(progression.Encounter.Phase, Is.EqualTo(EncounterPhase.OrdinaryWave));
            progression.ResetEncounterToZoneCheckpoint();
            Assert.That(opening.CompletedEncounter.Wave, Is.Zero);
            Assert.That(opening.NextEncounter.Wave, Is.EqualTo(1));
            Assert.That(opening.NextEncounter.Phase, Is.EqualTo(EncounterPhase.OrdinaryWave));
            Assert.That(cycle.CompletedEncounter.Zone, Is.EqualTo(1));
            Assert.That(cycle.CompletedEncounter.Phase, Is.EqualTo(EncounterPhase.BossWave));
            Assert.That(cycle.NextEncounter.Zone, Is.Zero);
        }

        [Test]
        public void CheckpointResetsWithinZoneAndPreservesCampaignTotals()
        {
            var progression = new CampaignProgression(new List<IReadOnlyList<int>>
            {
                new[] { 1 }, new[] { 1, 2 }
            });
            for (int i = 0; i < 5; i++)
                progression.CompleteEncounter();
            EncounterState beforeReset = progression.Encounter;

            progression.ResetEncounterToZoneCheckpoint();

            Assert.That(beforeReset.Level, Is.EqualTo(1));
            Assert.That(beforeReset.Wave, Is.EqualTo(1));
            Assert.That(progression.Encounter.Zone, Is.EqualTo(1));
            Assert.That(progression.Encounter.Level, Is.Zero);
            Assert.That(progression.Encounter.Wave, Is.Zero);
            Assert.That(progression.Encounter.Phase, Is.EqualTo(EncounterPhase.OrdinaryWave));
            Assert.That(progression.Campaign.CompletedLevels, Is.EqualTo(2));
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
        public void CampaignCheckpointResumesAtNextEncounterAcrossBossAndCycle()
        {
            IReadOnlyList<IReadOnlyList<int>> definition = new[] { new[] { 1 } };
            var progression = new CampaignProgression(definition);
            progression.CompleteEncounter();

            progression = CampaignSaveData.RestoreProgression(definition, CampaignSaveData.CaptureProgression(progression));
            Assert.That(progression.Encounter.Phase, Is.EqualTo(EncounterPhase.BossWave));
            Assert.That(progression.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.CycleCompleted));

            progression = CampaignSaveData.RestoreProgression(definition, CampaignSaveData.CaptureProgression(progression));
            Assert.That(progression.Encounter.Phase, Is.EqualTo(EncounterPhase.OrdinaryWave));
            Assert.That(progression.Encounter.Wave, Is.Zero);
            Assert.That(progression.Campaign.Cycle, Is.EqualTo(1));
            Assert.That(progression.Campaign.CompletedLevels, Is.EqualTo(1));
        }

        [Test]
        public void EarlierCheckpointKeepsKnownTotalsAndDefaultsAbsentCounters()
        {
            var save = UnityEngine.JsonUtility.FromJson<CampaignSaveDto>(
                "{\"version\":1,\"cycle\":3,\"completedLevels\":12}");
            var restored = CampaignSaveData.RestoreProgression(new[] { new[] { 1 } }, save);
            Assert.That(restored.Campaign.Cycle, Is.EqualTo(3));
            Assert.That(restored.Campaign.CompletedLevels, Is.EqualTo(12));
            Assert.That(restored.Campaign.CompletedWaves, Is.Zero);
            Assert.That(restored.Campaign.CompletedZones, Is.Zero);
        }

        [Test]
        public void NgPlusScalingSaturatesBeforeOverflow()
        {
            Assert.That(NewGamePlusScaling.Scale(100, 2), Is.EqualTo(156));
            Assert.That(NewGamePlusScaling.Scale(long.MaxValue / 2, 100), Is.EqualTo(long.MaxValue));
        }
    }
}
