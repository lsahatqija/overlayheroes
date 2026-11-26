using UnityEngine;
using Sisus.Init;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{

public class XPText : MonoBehaviour<EconomyManager>
{
    EconomyManager m_EconomyManager;
    Label m_xpText;

    protected override void Init(EconomyManager economyManager)
    {
        this.m_EconomyManager = economyManager;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        m_EconomyManager.Essence.OnValueChanged += UpdateText;
        m_xpText = ToolkitView.Mount(this, "Hud", 10f).Q<Label>("essence");
        UpdateText(m_EconomyManager.Essence.Value);
    }

    void UpdateText(System.Numerics.BigInteger essence)
    {
        if (m_xpText != null)
        {
            m_xpText.text = $"Essence: {essence}";
        }
    }

    void OnDestroy()
    {
        if (m_EconomyManager != null) m_EconomyManager.Essence.OnValueChanged -= UpdateText;
    }
}
}
