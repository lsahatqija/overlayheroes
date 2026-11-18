using System;
using System.Collections.Generic;
using NUnit.Framework;
using OverlayHeroes.Runtime;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class Phase7PlatformTests
    {
        [Test]
        public void RetiringAnActorRemovesDomainMembershipImmediately()
        {
            object actor = new object();
            var party = new List<object> { actor };
            Assert.That(PartyRetirement.Retire(party, actor), Is.True);
            Assert.That(party, Is.Empty);
            Assert.That(PartyRetirement.Retire(party, actor), Is.False);
        }

        [Test]
        public void SuspensionCatchUpRejectsClockRollbackAndCapsLongAbsences()
        {
            DateTime now = new DateTime(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc);
            Assert.That(SuspensionCatchUpPolicy.Clamp(now, now.AddMinutes(-1)), Is.EqualTo(TimeSpan.Zero));
            Assert.That(SuspensionCatchUpPolicy.Clamp(now, now.AddMinutes(20)), Is.EqualTo(TimeSpan.FromMinutes(20)));
            Assert.That(SuspensionCatchUpPolicy.Clamp(now, now.AddDays(2)), Is.EqualTo(SuspensionCatchUpPolicy.MaximumCatchUp));
        }
    }
}
