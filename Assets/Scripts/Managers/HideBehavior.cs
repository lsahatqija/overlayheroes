using UnityEngine;
using System.Collections.Generic;

public class HideBehavior : MonoBehaviour
{
    bool isHidden = false;

    GameObject[] s_CanvasObejcts;

    GameObject[] s_CharacterContainers;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Initialize();   
    }

    private void Initialize()
    {
        s_CanvasObejcts = GameObject.FindGameObjectsWithTag("UICanvas");
        s_CharacterContainers = GameObject.FindGameObjectsWithTag("CharacterHolder");
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F3))
        {
            ToggleMenus();
            ToggleCharacters();
        }
    }

    void ToggleMenus()
    {
        isHidden = !isHidden;

        foreach (GameObject c in s_CanvasObejcts)
            c.SetActive(!isHidden);     // true if not hidden
    }

    void ToggleCharacters()
    {
        float loc = isHidden ? -10f : 0f;
        foreach (GameObject c in s_CharacterContainers)
        {
            c.transform.position = Vector3.up * loc;
        }
    }
}
