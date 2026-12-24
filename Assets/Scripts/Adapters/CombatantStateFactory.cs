using System;
using OverlayHeroes.Combat;

namespace OverlayHeroes.Runtime
{
    public static class CombatantStateFactory
    {
        public static CombatantState Create(string id, CombatFaction faction, ActorStats stats,
            float health, float stamina, bool preventOneShot)
        {
            return new CombatantState(id, faction, ToCombatStats(stats), health, stamina, preventOneShot);
        }

        internal static CombatStats ToCombatStats(ActorStats stats)
        {
            if (stats == null)
                throw new ArgumentNullException(nameof(stats));
            return new CombatStats
            {
                MaximumHealth = stats.s_MaximumHealth,
                HealthRegeneration = stats.s_HealthRegeneration,
                MaximumStamina = stats.s_MaximumStamina,
                StaminaRegeneration = stats.s_StaminaRegeneration,
                AttackDamage = stats.s_AttackDamage,
                AttackSpeed = stats.s_AttackSpeed,
                AlchemyEfficiency = stats.s_AlchemyEfficiency,
                ArcanePower = stats.s_ArcaneEfficiency,
                HolyPower = stats.s_HolyPower,
                Discovery = stats.s_ItemDropChance,
                Luck = stats.Luck,
                UsesProgressionRatings = true,
                CriticalChance = stats.s_CriticalChance,
                CriticalMultiplier = stats.s_CriticalDamageMultiplier,
                DodgeChance = stats.s_DodgeChance,
                HealingEfficiency = stats.s_MiracleEfficiency,
                PhysicalResistance = stats.s_PhysicalResistance,
                ArcaneResistance = stats.s_ArcaneResistance,
                HolyResistance = stats.s_MiracleResistance,
                PoisonResistance = stats.s_ResistancePoison,
                FreezeResistance = stats.s_ResistanceFreeze,
                CurseResistance = stats.s_ResistanceCurse,
                BleedResistance = stats.s_ResistanceBleed
            };
        }
    }
}
