using UnityEngine;
using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{

public class HideBehavior : MonoBehaviour
{
    bool isHidden = false;

    GameObject[] s_CanvasObejcts;

    GameObject[] s_CharacterContainers;
    Camera mainCamera;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Initialize();
        EventBus.Subscribe(GameEvent.ToggleGameVisibility, ToggleVisibility);
    }

    void OnDestroy() => EventBus.Unsubscribe(GameEvent.ToggleGameVisibility, ToggleVisibility);

    private void Initialize()
    {
        s_CanvasObejcts = GameObject.FindGameObjectsWithTag("UICanvas");
        mainCamera = Camera.main;
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F3))
        {
            ToggleVisibility(null);
        }
    }

    void ToggleVisibility(object _)
    {
        isHidden = !isHidden;
        ToggleCharacters();
    }

    void ToggleMenus()
    {
        foreach (GameObject c in s_CanvasObejcts)
            c.SetActive(!isHidden);     // true if not hidden
    }

    void ToggleCharacters()
    {
        /*float loc = isHidden ? -10f : 0f;
        foreach (GameObject c in s_CharacterContainers)
        {
            c.transform.position = Vector3.up * loc;
        }*/

        mainCamera.cullingMask = isHidden ? 0 : -1; // 0 = nothing, -1 = everything
    }
}
}
