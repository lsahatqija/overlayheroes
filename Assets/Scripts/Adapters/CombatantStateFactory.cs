using System;
using OverlayHeroes.Combat;

namespace OverlayHeroes.Runtime
{
    public static class CombatantStateFactory
    {
        public static CombatantState Create(string id, CombatFaction faction, ActorStats stats,
            float health, float stamina, bool preventOneShot)
        {
            if (stats == null)
                throw new ArgumentNullException(nameof(stats));

            var combatStats = new CombatStats();
            UpdateStats(combatStats, stats);

            return new CombatantState(id, faction, combatStats, health, stamina)
            {
                PreventOneShot = preventOneShot
            };
        }

        public static void UpdateStats(CombatantState combatant, ActorStats stats)
        {
            if (combatant == null)
                throw new ArgumentNullException(nameof(combatant));
            UpdateStats(combatant.Stats, stats);
        }

        private static void UpdateStats(CombatStats combatStats, ActorStats stats)
        {
            if (stats == null)
                throw new ArgumentNullException(nameof(stats));
            combatStats.MaximumHealth = stats.s_MaximumHealth;
            combatStats.HealthRegeneration = stats.s_HealthRegeneration;
            combatStats.MaximumStamina = stats.s_MaximumStamina;
            combatStats.StaminaRegeneration = stats.s_StaminaRegeneration;
            combatStats.AttackDamage = stats.s_AttackDamage;
            combatStats.AttackSpeed = stats.s_AttackSpeed;
            combatStats.AlchemyEfficiency = stats.s_AlchemyEfficiency;
            combatStats.CriticalChance = stats.s_CriticalChance;
            combatStats.CriticalMultiplier = stats.s_CriticalDamageMultiplier;
            combatStats.DodgeChance = stats.s_DodgeChance;
            combatStats.HealingEfficiency = stats.s_MiracleEfficiency;
            combatStats.PhysicalResistance = stats.s_PhysicalResistance;
            combatStats.ArcaneResistance = stats.s_ArcaneResistance;
            combatStats.HolyResistance = stats.s_MiracleResistance;
            combatStats.PoisonResistance = stats.s_ResistancePoison;
            combatStats.FreezeResistance = stats.s_ResistanceFreeze;
            combatStats.CurseResistance = stats.s_ResistanceCurse;
            combatStats.BleedResistance = stats.s_ResistanceBleed;
        }
    }
}
