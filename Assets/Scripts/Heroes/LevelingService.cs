using System;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    public static class LevelingService
    {
        internal static (Attributes Attributes, ActorStats Stats, int NextCost) CalculateHero(HeroData data, int level)
        {
            if (data == null || data.heroAttributes == null || data.baseStats == null)
                throw new InvalidOperationException("Hero data, attributes, or base stats are missing.");
            if (level < 1)
                throw new ArgumentOutOfRangeException(nameof(level));

            int growthLevel = level - 1;
            Attributes attributes = LevelUtils.LevelAttributes(data.heroAttributes, growthLevel,
                data.PrimaryAttribute, data.SecondaryAttribute, data.TertiaryAttribute);
            ActorStats stats = LevelUtils.LevelActorStats(data.baseStats, attributes, growthLevel);
            return (attributes, stats, EssenceCost(level));
        }

        internal static (Attributes Attributes, ActorStats Stats, int Reward) CalculateEnemy(EnemyData data, int scalingLevel,
            float essenceMultiplier)
        {
            if (data == null || data.enemyAttributes == null || data.baseStats == null)
                throw new InvalidOperationException("Enemy data, attributes, or base stats are missing.");
            if (scalingLevel < 0)
                throw new ArgumentOutOfRangeException(nameof(scalingLevel));

            Attributes attributes = LevelUtils.LevelAttributesGeneric(data.enemyAttributes, scalingLevel);
            // Enemy stats historically use authored attributes, while the displayed attributes scale separately.
            ActorStats stats = LevelUtils.LevelActorStats(data.baseStats, data.enemyAttributes, scalingLevel);
            return (attributes, stats, (int)(data.essenceReward + Mathf.Pow(scalingLevel, essenceMultiplier)));
        }

        public static bool TryGrantLevels(Hero hero, int levels) => TryApplyLevels(hero, levels, null);

        internal static bool TryPurchaseLevel(Hero hero, EconomyManager economy) =>
            TryApplyLevels(hero, 1, economy);

        internal static bool CanLevel(Hero hero) =>
            hero != null && hero.IsInitialized && hero.IsAlive && hero.isActiveAndEnabled &&
            hero.m_HeroManager?.GetHeroParty()?.Contains(hero) == true &&
            hero.m_GameManager != null && !hero.m_GameManager.IsEncounterResting &&
            hero.currentLevel.Value >= 1 && hero.currentLevel.Value < int.MaxValue;

        private static bool TryApplyLevels(Hero hero, int levels, EconomyManager economy)
        {
            if (!CanLevel(hero) || hero.LevelingInProgress || levels <= 0 ||
                levels > int.MaxValue - hero.currentLevel.Value)
                return false;

            HeroData data = hero.GetHeroData();
            if (data == null || data.heroAttributes == null || data.baseStats == null)
                return false;

            int targetLevel = hero.currentLevel.Value + levels;
            var result = CalculateHero(data, targetLevel);
            if (!(result.Stats.s_MaximumHealth > 0f) || float.IsInfinity(result.Stats.s_MaximumHealth) ||
                !(result.Stats.s_MaximumStamina >= 0f) || float.IsInfinity(result.Stats.s_MaximumStamina))
                return false;

            hero.LevelingInProgress = true;
            try
            {
                if (economy != null && !economy.TryCommitEssenceCharge(EssenceCost(hero.currentLevel.Value)))
                    return false;

                hero.ApplyLevelUp(targetLevel, result.Attributes, result.Stats, result.NextCost);
                economy?.Essence.NotifyCommittedValue();
                hero.NotifyLevelUp();
                return true;
            }
            finally
            {
                hero.LevelingInProgress = false;
            }
        }

        private static int EssenceCost(int level) =>
            (int)Math.Min(int.MaxValue, (double)(100f * Mathf.Pow(level, 1.15f)));
    }

    internal static class LevelUpRestoration
    {
        internal static float Calculate(float previousCurrent, float newMaximum) =>
            Mathf.Clamp(previousCurrent + 0.30f * newMaximum, 0.50f * newMaximum, newMaximum);
    }
}
