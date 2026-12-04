using OverlayHeroes.Combat;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    [System.Serializable]
    public struct ActorSprites
    {
        public Sprite idle;
        public Sprite death;
        public Sprite attack;
        public Sprite ability;
        public Sprite ultimate;
        public Sprite levelup;
        public Sprite recovery;
        public Sprite resting;
    }

    [DisallowMultipleComponent]
    public sealed class ActorPresentation : MonoBehaviour
    {
        private enum ActorSpriteState { Idle, Attack, Death, LevelUp, Recovery, Resting, Intro }

        private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
        private static readonly int Attack = Animator.StringToHash("Base Layer.Attack");
        private static readonly int Ability = Animator.StringToHash("Base Layer.Ability");
        private static readonly int Ultimate = Animator.StringToHash("Base Layer.Ultimate");
        private static readonly int Death = Animator.StringToHash("Base Layer.Death");

        // Damaged-Red.anim has unweighted, zero-slope keys. Green and blue share a curve.
        private const float HitDuration = .8333333f;
        private static readonly AnimationCurve HitRed = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(.05f, .5188679f),
            new Keyframe(.16666667f, 1f),
            new Keyframe(.28333333f, .52156866f),
            new Keyframe(.4f, 1f),
            new Keyframe(.51666665f, .52156866f),
            new Keyframe(HitDuration, 1f));
        private static readonly AnimationCurve HitGreenBlue = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(.05f, 0f),
            new Keyframe(.16666667f, 1f),
            new Keyframe(.28333333f, 0f),
            new Keyframe(.4f, 1f),
            new Keyframe(.51666665f, 0f),
            new Keyframe(HitDuration, 1f));

        // Match the authored breathing cycle while giving hits a faster cadence.
        private const float RecoveryPulsePeriod = 2f;
        private static readonly Color RecoveryTint = new Color(.45f, 1f, .45f);

        [SerializeField] private Animator animator;
        [SerializeField] private ActorSprites sprites;

        public Animator AnimationDriver => animator != null ? animator : GetComponentInChildren<Animator>();

        internal bool HasBindings => AnimationDriver is { } driver && driver != null &&
            driver.GetComponentInChildren<SpriteRenderer>() != null;

        private Actor actor;
        private SpriteRenderer sprite;
        private SpriteRenderer[] hoverSprites;
        private ActorSpriteState? state;
        private float recoveryStarted;
        private float hitStarted = float.NegativeInfinity;
        private Color baseTint;
        private bool tintApplied;
        private bool castVisualInterrupted;

        internal void Bind(Actor actor)
        {
            this.actor = actor;
            animator = AnimationDriver;
            sprite = animator != null
                ? animator.GetComponentInChildren<SpriteRenderer>()
                : GetComponentInChildren<SpriteRenderer>();
            if (sprite == null)
                return;

            hoverSprites = GetComponentsInChildren<SpriteRenderer>();
            baseTint = sprite.color;
            if (sprites.idle == null)
                sprites.idle = sprite.sprite;
            Refresh();
        }

        internal void Refresh()
        {
            if (actor == null || sprite == null || !isActiveAndEnabled)
                return;

            if (!actor.IsCasting)
                castVisualInterrupted = false;
            else if (actor.IsAscending || actor.Activity == CombatActivity.Resting)
                castVisualInterrupted = true;

            ActorSpriteState next = CurrentState();
            if (state == next)
                return;

            bool wasAttacking = state == ActorSpriteState.Attack;
            state = next;
            SetSprite(next);
            switch (next)
            {
                case ActorSpriteState.Death:
                    hitStarted = float.NegativeInfinity;
                    ClearTint();
                    Play(Death);
                    break;
                case ActorSpriteState.Attack:
                    int attackState = actor.CastAnimation switch
                    {
                        AbilityAnimation.Ability => Ability,
                        AbilityAnimation.Ultimate => Ultimate,
                        _ => Attack
                    };
                    Play(HasAnimator && animator.HasState(0, attackState) ? attackState : Attack);
                    break;
                case ActorSpriteState.Recovery:
                    recoveryStarted = Time.time;
                    break;
                case ActorSpriteState.Intro:
                case ActorSpriteState.LevelUp:
                    Play(Idle);
                    break;
                case ActorSpriteState.Resting:
                    if (wasAttacking)
                        Play(Idle);
                    break;
            }
        }

        private ActorSpriteState CurrentState()
        {
            if (!actor.IsAlive)
                return ActorSpriteState.Death;
            if (actor.IsIntroducing)
                return ActorSpriteState.Intro;
            if (actor.IsAscending)
                return ActorSpriteState.LevelUp;
            if (actor.Activity == CombatActivity.Resting)
                return ActorSpriteState.Resting;
            if (actor.IsCasting && !castVisualInterrupted)
                return ActorSpriteState.Attack;
            return actor.Activity == CombatActivity.Recovering ? ActorSpriteState.Recovery : ActorSpriteState.Idle;
        }

        internal void PlayHit()
        {
            if (sprite != null && isActiveAndEnabled)
            {
                hitStarted = Time.time;
                ApplyTint();
            }
        }

        private void LateUpdate()
        {
            Refresh();
            ApplyTint();
        }

        private void ApplyTint()
        {
            if (sprite == null || state == ActorSpriteState.Death)
                return;

            float hitElapsed = Time.time - hitStarted;
            if (hitElapsed < HitDuration)
            {
                float greenBlue = HitGreenBlue.Evaluate(hitElapsed);
                SetTint(new Color(HitRed.Evaluate(hitElapsed), greenBlue, greenBlue));
                return;
            }

            if (state != ActorSpriteState.Recovery)
            {
                ClearTint();
                return;
            }

            float phase = Mathf.Repeat((Time.time - recoveryStarted) / RecoveryPulsePeriod, 1f);
            float strength = Mathf.Sin(phase * Mathf.PI);
            SetTint(Color.Lerp(baseTint, RecoveryTint, strength));
        }

        private bool HasAnimator => animator != null && animator.isActiveAndEnabled
            && animator.runtimeAnimatorController != null && animator.layerCount > 0;

        private void Play(int animation)
        {
            if (HasAnimator && animator.HasState(0, animation))
                animator.Play(animation, 0, 0f);
        }

        private void SetSprite(ActorSpriteState next)
        {
            Sprite selected = next switch
            {
                ActorSpriteState.Attack => actor.CastAnimation switch
                {
                    AbilityAnimation.Ability => sprites.ability != null ? sprites.ability : sprites.attack,
                    AbilityAnimation.Ultimate => sprites.ultimate != null ? sprites.ultimate : sprites.attack,
                    _ => sprites.attack
                },
                ActorSpriteState.Death => sprites.death,
                ActorSpriteState.Intro or ActorSpriteState.LevelUp => sprites.levelup,
                ActorSpriteState.Recovery => sprites.recovery,
                ActorSpriteState.Resting => sprites.resting,
                _ => sprites.idle
            };
            sprite.sprite = selected != null ? selected : sprites.idle;
        }

        private void ClearTint()
        {
            if (!tintApplied || sprite == null)
                return;
            SetTint(baseTint);
            tintApplied = false;
        }

        private void SetTint(Color tint)
        {
            tint.a = sprite.color.a;
            sprite.color = tint;
            tintApplied = true;
        }

        private void OnDisable()
        {
            hitStarted = float.NegativeInfinity;
            ClearTint();
        }

        private void OnMouseEnter() => SetHoverOpacity(.2f);
        private void OnMouseExit() => SetHoverOpacity(1f);

        private void SetHoverOpacity(float alpha)
        {
            if (hoverSprites == null)
                return;

            foreach (var renderer in hoverSprites)
            {
                if (renderer == null || renderer.gameObject == gameObject)
                    continue;
                Color color = renderer.color;
                color.a = alpha;
                renderer.color = color;
            }
        }
    }
}
