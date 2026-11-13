using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;

namespace OverlayHeroes.Runtime
{

public class InteractiveButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    TextMeshProUGUI buttonText;
    [SerializeField] private string hoverText;
    bool allowText;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        buttonText = GetComponentInChildren<TextMeshProUGUI>();
        buttonText.SetText("");
        allowText = true;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (buttonText != null && allowText)
        {
            buttonText.SetText(hoverText);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (buttonText != null)
        {
            buttonText.SetText("");
        }
    }

    public void ToggleAllowText()
    {
        allowText = !allowText;
        if (!allowText && buttonText != null)
        {
            buttonText.SetText("");
        }
    }
}
}
