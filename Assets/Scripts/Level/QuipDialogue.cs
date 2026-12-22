using UnityEngine;

namespace OverlayHeroes.Runtime
{
    public enum QuipTrigger
    {
        OnRecruit = 0,
        // Keep existing serialized trigger values after removing OnLevelUp.
        OnAscend = 2, OnDeath, OnKill, OnDamageDealt, OnDamageTaken,
        OnAbilityUsed, OnHealed, OnHealingDealt, OnRecovery, OnRecovered
    }

    public enum QuipCooldown { Seconds, Waves }

    [CreateAssetMenu(fileName = "QuipDialogue", menuName = "Overlay Heroes/Quip Dialogue")]
    public sealed class QuipDialogue : ScriptableObject
    {
        public const string ResourcesPath = "Dialogue/QuipDialogue";

        public HeroClass Actor;
        public QuipTrigger Trigger;
        [TextArea] public string Text;
        [Range(0f, 1f), Tooltip("Chance to play when this line is selected for an event.")]
        public float Chance = .2f;
        public QuipCooldown Cooldown;
        [Min(0f)] public float CooldownSeconds = 15f;
        [Min(1)] public int CooldownWaves = 1;
    }
}
