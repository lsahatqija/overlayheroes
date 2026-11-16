using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class StatusCanvas : MonoBehaviour
{
    public void InitializeCanvas(StatusEffectHandler statusEffectHandler)
    {
        enabled = false; // Status meters are presented by the actor's UI Toolkit document.
    }
}
}
