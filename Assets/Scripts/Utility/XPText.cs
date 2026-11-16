using UnityEngine;
using Sisus.Init;
using TMPro;

namespace OverlayHeroes.Runtime
{

public class XPText : MonoBehaviour<EconomyManager>
{
    EconomyManager m_EconomyManager;
    TextMeshProUGUI m_xpText;

    protected override void Init(EconomyManager economyManager)
    {
        this.m_EconomyManager = economyManager;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        m_EconomyManager.Essence.OnValueChanged += UpdateText;
        TryGetComponent(out m_xpText);
        UpdateText(0);
    }

    void UpdateText(long essence)
    {
        if (m_xpText != null)
        {
            m_xpText.SetText($"Essence {essence}");
        }
    }
}
}
