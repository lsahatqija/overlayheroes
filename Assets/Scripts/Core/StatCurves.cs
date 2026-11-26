using System;

namespace OverlayHeroes.Combat
{
    public static class StatCurves
    {
        public const float MitigationConstant = 100f;
        public const float BuildupConstant = 100f;

        public static float DamageReduction(float rating) => Reduction(rating, MitigationConstant);
        public static float BuildupReduction(float rating) => Reduction(rating, BuildupConstant);

        private static float Reduction(float rating, float scale)
        {
            if (!(rating > 0f)) return 0f;
            return Math.Min(.99999994f, (float)(1d - scale / ((double)rating + scale)));
        }

        public static float Bounded(float rating, float baseline, float ceiling, float scale)
        {
            if (!(rating > 0f)) return baseline;
            double log = Math.Log(1d + (double)rating / scale);
            double fraction = 1d - 1d / (1d + log);
            return Math.Min(ceiling * .99999994f, (float)(baseline + (ceiling - baseline) * fraction));
        }
    }
}
