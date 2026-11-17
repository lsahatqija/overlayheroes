using System;

namespace OverlayHeroes.Runtime
{
    public static class SuspensionCatchUpPolicy
    {
        public static readonly TimeSpan MaximumCatchUp = TimeSpan.FromHours(8);

        public static TimeSpan Clamp(DateTime suspendedUtc, DateTime resumedUtc)
        {
            TimeSpan elapsed = resumedUtc - suspendedUtc;
            if (elapsed <= TimeSpan.Zero) return TimeSpan.Zero;
            return elapsed > MaximumCatchUp ? MaximumCatchUp : elapsed;
        }
    }
}
