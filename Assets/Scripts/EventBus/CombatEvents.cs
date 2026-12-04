using OverlayHeroes.Core;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{
    public static class CombatEvents
    {
        public static readonly Signal<DamageObject> DamageResolved = new Signal<DamageObject>();
        public static readonly Signal<HealInfo> HealingResolved = new Signal<HealInfo>();
        public static readonly Signal<StatusEffectInfo> StatusActivated = new Signal<StatusEffectInfo>();
        public static readonly Signal<StatusEffectInfo> StatusExpired = new Signal<StatusEffectInfo>();
        public static readonly Signal<DamageInfo> EnemyDefeated = new Signal<DamageInfo>();

        public static float ApplyDamage(DamageInfo damage) => CombatCommands.ApplyDamage(damage);
        public static float ApplyHealing(HealInfo healing) => CombatCommands.ApplyHealing(healing);
        public static void ApplyStatus(StatusEffectInfo effect) => CombatCommands.ApplyStatus(effect);
        public static void ApplyBuff(BuffInfo buff) => CombatCommands.ApplyBuff(buff);

        internal static void PublishHealing(HealInfo applied)
        {
            EncounterLog.Heal(applied);
            HealingResolved.PublishSafely(applied, UnityEngine.Debug.LogException);
        }
    }

    internal static class CombatCommands
    {
        public static float ApplyDamage(DamageInfo damage) =>
            damage?.Target != null ? damage.Target.TakeDamage(damage) : 0f;

        public static float ApplyHealing(HealInfo healing)
        {
            if (healing?.Target == null || !healing.Target.CanReceiveAbilityEffects)
                return 0f;

            float applied = healing.Target.Heal(healing);
            if (applied > 0f)
                CombatEvents.PublishHealing(new HealInfo(healing.Healer, healing.Target, applied,
                    healing.CritChance, healing.CritMultiplier, healing.CanBeDodged));
            return applied;
        }

        public static void ApplyStatus(StatusEffectInfo effect)
        {
            if (effect?.Target != null && effect.Target.TryGetComponent(out StatusEffectHandler handler))
                handler.ApplyMeter(effect);
        }

        public static void ApplyBuff(BuffInfo buff)
        {
            if (buff?.Target != null && buff.Target.CanReceiveAbilityEffects &&
                buff.Target.TryGetComponent(out HeroBuffHandler handler))
                handler.ReceiveBuff(buff);
        }
    }

    public static class RuntimeEvents
    {
        public static readonly Signal<Hero> HeroRecruited = new Signal<Hero>();
        public static readonly Signal<Hero> HeroLeveledUp = new Signal<Hero>();
        public static readonly Signal<Unit> HeroPartyWiped = new Signal<Unit>();
        public static readonly Signal<Hero> HeroInspect = new Signal<Hero>();
        public static readonly Signal<IReadOnlyList<Enemy>> EnemyRosterSpawned = new Signal<IReadOnlyList<Enemy>>();
        public static readonly Signal<List<Enemy>> EnemyPartySpawned = new Signal<List<Enemy>>();
        public static readonly Signal<System.Guid> EnemyPartyWiped = new Signal<System.Guid>();
        public static readonly Signal<Enemy> EnemyInspect = new Signal<Enemy>();
        public static readonly Signal<Unit> GameStarted = new Signal<Unit>();
        public static readonly Signal<Unit> GameOver = new Signal<Unit>();
        public static readonly Signal<GameState> GameStateChanged = new Signal<GameState>();
        public static readonly Signal<LevelSO> WaveCompleted = new Signal<LevelSO>();
        public static readonly Signal<LevelSO> LevelCompleted = new Signal<LevelSO>();
        public static readonly Signal<Unit> ZoneCompleted = new Signal<Unit>();
        public static readonly Signal<LevelSO> BossSpawned = new Signal<LevelSO>();
        public static readonly Signal<LevelSO> BossDefeated = new Signal<LevelSO>();
        public static readonly Signal<TarotCard> TarotCardEquipped = new Signal<TarotCard>();
        public static readonly Signal<TarotCard> TarotCardInspect = new Signal<TarotCard>();
        public static readonly Signal<Unit> ToggleGameVisibility = new Signal<Unit>();
        public static readonly Signal<float> CharacterSizeChanged = new Signal<float>();
        public static readonly Signal<DialogueMode> DialogueModeChanged = new Signal<DialogueMode>();
    }
}
