using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

public class StatusCanvas : MonoBehaviour
{
    StatusEffectHandler m_StatusEffectHandler;
    [SerializeField] Slider m_PoisonMeter;
    [SerializeField] Slider m_CurseMeter;
    [SerializeField] Slider m_FreezeMeter;
    [SerializeField] Slider m_BleedMeter;

    public void InitializeCanvas(StatusEffectHandler statusEffectHandler)
    {
        m_StatusEffectHandler = statusEffectHandler;
    }

    private void Update()
    {
        if (m_PoisonMeter != null)
        {
            if (m_StatusEffectHandler.m_PoisonMeter > 0f)
                m_PoisonMeter.gameObject.SetActive(true);
            else
                m_PoisonMeter.gameObject.SetActive(false);
            m_PoisonMeter.value = m_StatusEffectHandler.m_PoisonMeter / 100f;
        }

        if (m_CurseMeter != null)
        {
            if (m_StatusEffectHandler.m_CurseMeter > 0f)
                m_CurseMeter.gameObject.SetActive(true);
            else
                m_CurseMeter.gameObject.SetActive(false);
            m_CurseMeter.value = m_StatusEffectHandler.m_CurseMeter / 100f;
        }

        if (m_FreezeMeter != null)
        {
            if (m_StatusEffectHandler.m_FreezeMeter > 0f)
                m_FreezeMeter.gameObject.SetActive(true);
            else
                m_FreezeMeter.gameObject.SetActive(false);
            m_FreezeMeter.value = m_StatusEffectHandler.m_FreezeMeter / 100f;
        }

        if (m_BleedMeter != null)
        {
            if (m_StatusEffectHandler.m_BleedMeter > 0f)
                m_BleedMeter.gameObject.SetActive(true);
            else
                m_BleedMeter.gameObject.SetActive(false);
            m_BleedMeter.value = m_StatusEffectHandler.m_BleedMeter / 100f;
        }
    }
}
}
