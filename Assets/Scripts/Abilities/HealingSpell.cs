using UnityEngine;

[CreateAssetMenu (fileName = "Healing Spell", menuName = "Ability/HealingSpell")]
public class HealingSpell : Ability
{
    public float BaseHealAmount = 10f;

    public override void ApplyEffect()
    {
        GameObject target = owner.FindWoundedAlly();
        target.TryGetComponent(out Hero ally);

        if (ally != null)
        {
            float healAmount = BaseHealAmount;
            healAmount *= casterStats.s_SpellEfficiency;
            ally.Heal(healAmount);
        }
    }

    public override bool CheckCondition()
    {
        GameObject target = owner.FindWoundedAlly();
        target.TryGetComponent(out Hero ally);

        return ally != null;
    }
}
