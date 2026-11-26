using System;
using System.Numerics;

namespace OverlayHeroes.Runtime
{
    internal static class ActorProgression
    {
        internal const int ReferencePoints = 99;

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

        internal static ActorStats Derive(ActorStats authored, Attributes starting, Attributes current)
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
            stats.s_MaximumHealth += 3f * vitality;
            stats.s_HealthRegeneration += .05f * (vitality + (float)willpower);
            stats.s_MaximumStamina += 2f * endurance;
            stats.s_StaminaRegeneration += .08f * endurance;
            stats.s_AttackDamage += .035f * strength;
            stats.s_ArcaneEfficiency += .035f * intelligence;
            stats.s_HolyPower += .035f * faith;
            stats.s_AlchemyEfficiency += .035f * willpower;
            stats.s_MiracleEfficiency += .018f * faith;
            stats.s_AttackSpeed = dexterity;
            stats.s_DodgeChance = dexterity + .25f * luck;
            stats.s_CriticalChance = luck;
            stats.s_PhysicalResistance += 5.5f * strength;
            stats.s_ArcaneResistance += willpower + .5f * intelligence;
            stats.s_MiracleResistance += willpower + .5f * faith;
            stats.s_ResistancePoison += 1.5f * constitution;
            stats.s_ResistanceFreeze += 1.5f * constitution;
            stats.s_ResistanceCurse += 1.5f * constitution;
            stats.s_ResistanceBleed += 1.5f * constitution;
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
