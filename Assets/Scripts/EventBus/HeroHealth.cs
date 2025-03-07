using UnityEngine;
public class HeroHealth : MonoBehaviour
{
    public HeroHealth()
    {
        EventBus.Subscribe(GameEvent.HeroDamaged, TakeDamage);
    }

    private void TakeDamage(object parameter)
    {
        DamageInfo damage = parameter as DamageInfo;
        if (damage != null && damage.Target == this.gameObject)
        {
            float finalDamage = damage.IsCrit ? damage.DamageAmount * 1.5f : damage.DamageAmount;
            Debug.Log($"{damage.Target.name} took {finalDamage} {damage.DamageType} damage from {damage.Attacker.name}");

            // Apply damage logic here (reduce health, trigger animations, etc.)
        }
    }
}
