using System;
using System.Collections;
using System.Collections.Generic;
using OverlayHeroes.Combat;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class HeroBuffHandler : MonoBehaviour
{
    private readonly Dictionary<string, ActiveBuff> active = new Dictionary<string, ActiveBuff>();

    public void ReceiveBuff(BuffInfo buff)
    {
        if (buff?.Target == null || buff.Target.gameObject != gameObject || !buff.Target.CanReceiveAbilityEffects ||
            buff.TimedModifiers?.modifiers.Count is not > 0 || !(buff.Duration > 0f) ||
            string.IsNullOrWhiteSpace(buff.RefreshGroup))
            return;

        RemoveBuff(buff.RefreshGroup);
        var effect = new ActiveBuff();
        active.Add(buff.RefreshGroup, effect);
        foreach (AbilityTimedModifierDefinition modifier in buff.TimedModifiers.modifiers)
        {
            float value = modifier.operation switch
            {
                ModifierOperation.Multiply => Mathf.Lerp(1f, modifier.value, buff.Strength),
                ModifierOperation.Add => modifier.value * buff.Strength,
                _ => modifier.value
            };
            effect.Handles.Add(buff.Target.ApplyModifier(new CombatModifier(buff.RefreshGroup,
                modifier.stat, modifier.operation, value, buff.RefreshGroup, ModifierStackingPolicy.Stack)));
        }
        effect.Expiry = StartCoroutine(ExpireBuff(buff));
    }

    private IEnumerator ExpireBuff(BuffInfo buff)
    {
        float remaining = buff.Duration;
        while (remaining > 0f)
        {
            yield return null;
            if (!buff.Target.IsDialogueActive)
                remaining -= Time.deltaTime;
        }

        active[buff.RefreshGroup].Expiry = null;
        RemoveBuff(buff.RefreshGroup);
    }

    private void OnDisable() => ClearBuffs();

    internal void ClearBuffs()
    {
        foreach (ActiveBuff effect in active.Values)
            DisposeBuff(effect);
        active.Clear();
    }

    private void RemoveBuff(string group)
    {
        if (active.Remove(group, out ActiveBuff effect))
            DisposeBuff(effect);
    }

    private void DisposeBuff(ActiveBuff effect)
    {
        if (effect.Expiry != null)
            StopCoroutine(effect.Expiry);
        foreach (IDisposable handle in effect.Handles)
            handle.Dispose();
    }

    private sealed class ActiveBuff
    {
        internal Coroutine Expiry;
        internal readonly List<IDisposable> Handles = new List<IDisposable>();
    }
}
}
