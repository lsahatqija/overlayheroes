using UnityEngine;

public class HeroAttack
{
    public void DealDamage(GameObject attacker, GameObject target, float damage, bool isCrit, string damageType)
    {
        DamageInfo damagePacket = new DamageInfo(attacker, target, damage, isCrit, damageType);
        EventBus.Publish(GameEvent.HeroDamaged, damagePacket);
    }
}
