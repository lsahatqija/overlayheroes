using OverlayHeroes.Core;

namespace OverlayHeroes.Runtime
{
    public static class CombatEvents
    {
        public static readonly Signal<DamageObject> DamageResolved = new Signal<DamageObject>();
        public static readonly Signal<HealInfo> HealingResolved = new Signal<HealInfo>();
        public static readonly Signal<StatusEffectInfo> StatusActivated = new Signal<StatusEffectInfo>();
        public static readonly Signal<StatusEffectInfo> StatusExpired = new Signal<StatusEffectInfo>();
        public static readonly Signal<DamageInfo> EnemyDefeated = new Signal<DamageInfo>();

        public static void ApplyDamage(DamageInfo damage) => damage?.Target?.TakeDamage(damage);

        public static void ApplyHealing(HealInfo healing)
        {
            if (healing?.Target == null)
                return;

            healing.Target.Heal(healing);
            HealingResolved.Publish(healing);
        }

        public static void ApplyStatus(StatusEffectInfo effect)
        {
            if (effect?.Target != null && effect.Target.TryGetComponent(out StatusEffectHandler handler))
                handler.ApplyMeter(effect);
        }

        public static void ApplyBuff(BuffInfo buff)
        {
            if (buff?.Target != null && buff.Target.TryGetComponent(out HeroBuffHandler handler))
                handler.ReceiveBuff(buff);
        }
    }
}
