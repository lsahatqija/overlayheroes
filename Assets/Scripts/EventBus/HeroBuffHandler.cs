using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class HeroBuffHandler : MonoBehaviour
{
    public void ReceiveBuff(BuffInfo buff)
    {
        if (buff != null && buff.Target != null && buff.Target.gameObject == gameObject)
        {
            Logging.Instance.Log($"{buff.Target.name} received {buff.BuffType} buff from {buff.Caster.name} for {buff.Duration} seconds", LoggingLevel.Verbose);

            // Apply buff logic here (increase stats, visual effects, etc.)
        }
    }
}
}
