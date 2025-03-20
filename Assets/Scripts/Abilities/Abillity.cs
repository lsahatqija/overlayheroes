using UnityEngine;
using System;
using UnityEngine.Rendering;

public abstract class Ability : ScriptableObject
{
    public string abilityName;
    public float cooldown;
    public string animationTrigger; // Animation state to play

    protected float lastUsedTime;
    protected Actor owner;

    protected ActorStats casterStats;

    public DamageType damageType;

    public void Initialize(Actor hero)
    {
        owner = hero;
    }

    public bool CanUse()
    {
        return Time.time >= lastUsedTime + cooldown && CheckCondition();
    }

    public void Use()
    {
        if (CheckCondition())
        {
            lastUsedTime = Time.time;
            owner.TriggerAbilityAnimation(animationTrigger, this);
        }
        else
            return;
    }

    // Each ability will implement its own condition check and effect application
    public abstract bool CheckCondition();
    public abstract void ApplyEffect();
}
