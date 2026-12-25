using System;
using System.Numerics;
using OverlayHeroes.Combat;

namespace OverlayHeroes.Runtime
{
    internal static class ActorProgression
    {
        internal const int ReferencePoints = Constants.IdealAllocationPoints;
        private const float OffensivePowerPerPoint = .024f;

        internal static int[] Weights(Attributes starting, Attributes ideal)
        {
            var weights = new int[Attributes.Kinds.Length];
            int total = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                AttributeList attribute = Attributes.Kinds[i];
                int weight = ideal == null ? 11 : ideal[attribute] - starting[attribute];
                if (weight < 0 || weight > ReferencePoints)
                    throw new InvalidOperationException("Ideal Allocation must be at or above starting attributes.");
                weights[i] = weight;
                total += weight;
            }

            if (total != ReferencePoints)
                throw new InvalidOperationException("Ideal Allocation must assign exactly 99 points.");
            return weights;
        }

        internal static AttributeList Recommend(Attributes starting, Attributes current, int[] weights, int nextPoint)
        {
            long best = long.MinValue;
            AttributeList selected = AttributeList.None;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] == 0)
                    continue;
                AttributeList attribute = Attributes.Kinds[i];
                long shortfall = (long)nextPoint * weights[i] - (long)(current[attribute] - starting[attribute]) * ReferencePoints;
                if (shortfall > best)
                {
                    best = shortfall;
                    selected = attribute;
                }
            }
            return selected;
        }

        internal static Attributes Allocate(Attributes starting, Attributes ideal, int level, Attributes current = null,
            int currentLevel = 1, AttributeList choice = AttributeList.None)
        {
            if (level < currentLevel || currentLevel < 1)
                throw new ArgumentOutOfRangeException(nameof(level));
            int[] weights = Weights(starting, ideal);
            Attributes result = (current ?? starting).Copy();

            // An untouched profile repeats its exact 99-point distribution every cycle.
            if (current == null)
            {
                int cycles = (level - 1) / ReferencePoints;
                for (int i = 0; i < weights.Length; i++)
                {
                    AttributeList attribute = Attributes.Kinds[i];
                    result[attribute] = checked(result[attribute] + cycles * weights[i]);
                }
                currentLevel += cycles * ReferencePoints;
            }

            for (int points = currentLevel; points < level; points++)
            {
                AttributeList selected = choice == AttributeList.None ? Recommend(starting, result, weights, points) : choice;
                result[selected] = checked(result[selected] + 1);
            }
            return result;
        }

        internal static ActorStats DeriveWithModifiers(ActorStats authored, Attributes starting, Attributes current,
            int level, ModifierSet modifiers)
        {
            Attributes effective = current.Copy();
            foreach (AttributeList attribute in Attributes.Kinds)
            {
                var stat = CombatStat.Vitality + ((int)attribute - (int)AttributeList.Vitality);
                float value = modifiers.Evaluate(stat, current[attribute]);
                effective[attribute] = (int)Math.Min(int.MaxValue,
                    Math.Max(0d, Math.Round(value, MidpointRounding.AwayFromZero)));
            }

            ActorStats stats = Derive(authored, starting, effective, level);
            // Luck itself is evaluated by CombatantState when read.
            stats.Luck = current.Luck;
            return stats;
        }

        internal static ActorStats Derive(ActorStats authored, Attributes starting, Attributes current, int level)
        {
            int vitality = current.Vitality - starting.Vitality;
            int strength = current.Strength - starting.Strength;
            int dexterity = current.Dexterity - starting.Dexterity;
            int intelligence = current.Intelligence - starting.Intelligence;
            int faith = current.Faith - starting.Faith;
            int endurance = current.Endurance - starting.Endurance;
            int willpower = current.Willpower - starting.Willpower;
            int constitution = current.Constitution - starting.Constitution;
            int luck = current.Luck - starting.Luck;

            ActorStats stats = authored.Copy();
            stats.Luck = current.Luck;
            stats.s_MaximumHealth += 3f * (level - 1) + 4f * vitality + 0.5f * (willpower + endurance + constitution);
            stats.s_MaximumStamina += 2f * endurance;
            // This logarithmic curve reaches half its cap at level 100 and its cap at 500.
            const double regenScale = 9801d / 301d;
            double regenProgress = Math.Log(1d + (Math.Min(level, 500) - 1) / regenScale) /
                Math.Log(1d + 499d / regenScale);
            float regenRate = (float)(.05d * regenProgress);
            stats.s_HealthRegeneration = 0.75f * stats.s_MaximumHealth * regenRate * Math.Max(0f, authored.s_HealthRegenerationMultiplier);
            float staminaRegeneration = level <= 100
                ? 1f + (stats.s_MaximumStamina * .025f - 1f) * (float)(2d * regenProgress)
                : stats.s_MaximumStamina * regenRate;
            stats.s_StaminaRegeneration = (staminaRegeneration + 5f) * Math.Max(0f, authored.s_StaminaRegenerationMultiplier);
            stats.s_AttackDamage += OffensivePowerPerPoint * strength;
            stats.s_ArcaneEfficiency += OffensivePowerPerPoint * intelligence;
            stats.s_HolyPower += OffensivePowerPerPoint * faith;
            stats.s_AlchemyEfficiency += OffensivePowerPerPoint * willpower;
            stats.s_MiracleEfficiency += .018f * faith;
            stats.s_AttackSpeed = StatCurves.Bounded(.5f * dexterity, authored.s_AttackSpeed, 3f, 25f);
            stats.s_DodgeChance = StatCurves.Bounded(.5f * dexterity + .25f * luck, authored.s_DodgeChance, .8f, 40f);
            stats.s_CriticalChance = StatCurves.Bounded(luck, authored.s_CriticalChance, .8f, 30f);
            stats.s_ItemDropChance = Math.Max(0f, authored.s_ItemDropChance - 1f) + luck;
            return stats;
        }

        internal static BigInteger Cost(int level) => ScaleEssence(100, 1_025_000_000_000L, level - 1);

        internal static BigInteger ScaleReward(BigInteger value, int level) =>
            ScaleEssence(value, 1_018_500_000_000L, Math.Max(0, level - 100));

        private static BigInteger ScaleEssence(BigInteger value, long scaledMultiplier, int exponent)
        {
            BigInteger scale = 1_000_000_000_000L;
            BigInteger result = value * scale;
            BigInteger factor = scaledMultiplier;
            for (; exponent > 0; exponent >>= 1)
            {
                if ((exponent & 1) != 0)
                    result = result * factor / scale;
                if (exponent > 1)
                    factor = factor * factor / scale;
            }

            return result / scale;
        }
    }
}
