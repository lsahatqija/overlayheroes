using System.Linq;
using System;
using System.Numerics;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    public static class LevelingService
    {
        private const int MaxLevelCostMultiplier = 4;
        private const int LevelAtMaxCostMultiplier = 10;

        internal static (Attributes Attributes, ActorStats Stats, BigInteger NextCost) CalculateHero(HeroData data, int level,
            Attributes current = null, int currentLevel = 1, AttributeList choice = AttributeList.None)
        {
            if (data == null || data.heroAttributes == null || data.baseStats == null)
                throw new InvalidOperationException("Hero data, attributes, or base stats are missing.");
            if (level < 1)
                throw new ArgumentOutOfRangeException(nameof(level));

            Attributes attributes = ActorProgression.Allocate(data.heroAttributes, data.idealAllocation, level, current, currentLevel, choice);
            BigInteger nextCost = LevelUpCost(level);
            return (attributes, ActorProgression.Derive(data.baseStats, data.heroAttributes, attributes, level), nextCost);

            //return (attributes, ActorProgression.Derive(data.baseStats, data.heroAttributes, attributes, level), ActorProgression.Cost(level));
        }

        private static BigInteger LevelUpCost(int level)
        {
            const int rampSteps = LevelAtMaxCostMultiplier - 1;
            int steps = Math.Min(level - 1, rampSteps);
            int multiplierNumerator = rampSteps + steps * (MaxLevelCostMultiplier - 1);
            return ActorProgression.Cost(level) * multiplierNumerator / rampSteps;
        }

        internal static (Attributes Attributes, ActorStats Stats, BigInteger Reward) CalculateEnemy(EnemyData data, int level, float difficulty)
        {
            if (data == null || data.enemyAttributes == null || data.baseStats == null)
                throw new InvalidOperationException("Enemy data, attributes, or base stats are missing.");
            Attributes attributes = ActorProgression.Allocate(data.enemyAttributes, data.idealAllocation, level);
            ActorStats stats = ActorProgression.Derive(data.baseStats, data.enemyAttributes, attributes, level);
            stats.s_MaximumHealth *= difficulty;
            stats.s_HealthRegeneration *= difficulty;
            stats.s_AttackDamage *= difficulty;
            stats.s_ArcaneEfficiency *= difficulty;
            stats.s_HolyPower *= difficulty;
            stats.s_AlchemyEfficiency *= difficulty;
            BigInteger reward = (BigInteger)Math.Max(0, data.essenceReward) * (4 + (int)data.EnemyType) * (level + 9L) / 56;
            reward = ActorProgression.ScaleReward(reward, level);
            return (attributes, stats, reward);
        }

        internal static int[] AllocateWaveLevels(BigInteger budget, int enemyCount)
        {
            var levels = new int[enemyCount];
            if (enemyCount == 0)
                return levels;

            int level = 1;
            int additionalUpgrades = 0;
            while (level < int.MaxValue)
            {
                BigInteger cost = LevelUpCost(level);
                if (budget < cost)
                    break;

                BigInteger roundCost = cost * enemyCount;
                if (budget < roundCost)
                {
                    additionalUpgrades = (int)(budget / cost);
                    break;
                }

                budget -= roundCost;
                level++;
            }

            for (int slot = 0; slot < levels.Length; slot++)
                levels[slot] = slot < additionalUpgrades ? level + 1 : level;
            return levels;
        }

        internal static int PartialCatchUp(double heroLevel, double enemyLevel) =>
            (int)Math.Round(Math.Max(0d, heroLevel - enemyLevel) * .25d, MidpointRounding.AwayFromZero);

        internal static BigInteger CostThroughLevel(int level)
        {
            BigInteger total = 0;
            for (int current = 1; current < level; current++)
                total += LevelUpCost(current);
            return total;
        }

        public static bool TryGrantLevels(Hero hero, int levels) => TryApplyLevels(hero, levels, null);

        internal static bool TryPurchaseLevel(Hero hero, EconomyManager economy, AttributeList choice = AttributeList.None) =>
            TryApplyLevels(hero, 1, economy, choice);

        internal static ActorStats Preview(Hero hero, AttributeList choice)
        {
            int level = hero.currentLevel.Value;
            HeroData data = hero.GetHeroData();
            Attributes attributes = ActorProgression.Allocate(data.heroAttributes, data.idealAllocation, level + 1,
                hero.GetAttributes(), level, choice);
            ActorStats stats = hero.DeriveEffectiveStats(attributes, level + 1);
            return hero.GetStatsSnapshot(CombatantStateFactory.ToCombatStats(stats), stats);
        }

        internal static AttributeList Recommend(Hero hero)
        {
            HeroData data = hero.GetHeroData();
            return ActorProgression.Recommend(data.heroAttributes, hero.GetAttributes(),
                ActorProgression.Weights(data.heroAttributes, data.idealAllocation), hero.currentLevel.Value);
        }

        internal static bool CanLevel(Hero hero) =>
            hero != null && hero.IsInitialized && hero.IsAlive && hero.isActiveAndEnabled &&
            hero.m_HeroManager?.GetHeroParty()?.Contains(hero) == true &&
            hero.m_GameManager != null && !hero.m_GameManager.IsEncounterResting &&
            hero.currentLevel.Value >= 1 && hero.currentLevel.Value < int.MaxValue;

        private static bool TryApplyLevels(Hero hero, int levels, EconomyManager economy, AttributeList choice = AttributeList.None)
        {
            if (!CanLevel(hero) || hero.LevelingInProgress || levels <= 0 ||
                (choice != AttributeList.None && Array.IndexOf(Attributes.Kinds, choice) < 0) ||
                (economy != null && economy.Essence.Value < hero.requiredEssence) ||
                levels > int.MaxValue - hero.currentLevel.Value)
                return false;

            HeroData data = hero.GetHeroData();
            if (data == null || data.heroAttributes == null || data.baseStats == null)
                return false;

            int previousLevel = hero.currentLevel.Value;
            int targetLevel = previousLevel + levels;
            var result = CalculateHero(data, targetLevel, hero.GetAttributes(), hero.currentLevel.Value, choice);
            ActorStats stats = hero.DeriveEffectiveStats(result.Attributes, targetLevel);
            if (!(stats.s_MaximumHealth > 0f) || float.IsInfinity(stats.s_MaximumHealth) ||
                !(stats.s_MaximumStamina >= 0f) || float.IsInfinity(stats.s_MaximumStamina))
                return false;

            hero.LevelingInProgress = true;
            try
            {
                BigInteger cost = hero.requiredEssence;
                if (economy != null && !economy.TryCommitEssenceCharge(cost))
                    return false;

                hero.ApplyLevelUp(targetLevel, result.Attributes, stats, result.NextCost);
                hero.m_GameManager.HeroLevelCommitted(hero, previousLevel);
                economy?.NotifyEssenceTransaction(-cost);
                hero.NotifyLevelUp();
                return true;
            }
            finally
            {
                hero.LevelingInProgress = false;
            }
        }

    }

    internal static class LevelUpRestoration
    {
        internal static float Calculate(float previousCurrent, float newMaximum) =>
            Mathf.Clamp(previousCurrent + 0.30f * newMaximum, 0.50f * newMaximum, newMaximum);
    }
}
