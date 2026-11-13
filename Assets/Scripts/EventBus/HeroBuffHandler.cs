using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class HeroBuffHandler : MonoBehaviour
{
    public HeroBuffHandler()
    {
        EventBus.Subscribe(GameEvent.BuffApplied, ReceiveBuff);
    }

    private void ReceiveBuff(object parameter)
    {
        BuffInfo buff = parameter as BuffInfo;
        if (buff != null && buff.Target == this.gameObject)
        {
            Logging.Instance.Log($"{buff.Target.name} received {buff.BuffType} buff from {buff.Caster.name} for {buff.Duration} seconds", LoggingLevel.Verbose);

            // Apply buff logic here (increase stats, visual effects, etc.)
        }
    }
}
}
