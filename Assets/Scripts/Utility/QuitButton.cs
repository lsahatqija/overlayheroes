using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OverlayHeroes.Runtime
{

public class QuitButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] TextMeshProUGUI quitText;
    bool quitPrimed;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        quitText.SetText("");
        quitPrimed = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        quitText.SetText("Quit?");
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        quitText.SetText("");
        quitPrimed = false;
    }

    public void Quit()
    {
        if (!quitPrimed)
        {
            quitPrimed = true;
            quitText.SetText("Are you Sure?");
            return;
        }

        Application.Quit();
    }
}
}
