using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System;
using OverlayHeroes.Core;

namespace OverlayHeroes.Runtime
{

public class HideBehavior : MonoBehaviour
{
    internal const KeyCode Shortcut = KeyCode.F3;

    bool isHidden = false;

    Camera mainCamera;
    IDisposable toggleSubscription;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Initialize();
        toggleSubscription = RuntimeEvents.ToggleGameVisibility.Subscribe(ToggleVisibility);
    }

    void OnDestroy() => toggleSubscription?.Dispose();

    private void Initialize()
    {
        mainCamera = Camera.main;
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(Shortcut))
        {
            ToggleVisibility(Unit.Value);
        }
    }

    void ToggleVisibility(Unit _)
    {
        isHidden = !isHidden;
        if (isHidden)
            CloseMenus();
        ToggleActorCanvases();
        ToggleCharacters();
    }

    static void CloseMenus()
    {
        foreach (Menu menu in FindObjectsByType<Menu>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            menu.CloseMenu();
        foreach (EnemyDetailMenu menu in FindObjectsByType<EnemyDetailMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            menu.CloseMenu();
    }

    void ToggleActorCanvases()
    {
        SetDocumentRootsVisible(FindObjectsByType<HeroCanvas>(FindObjectsInactive.Include, FindObjectsSortMode.None), !isHidden);
        SetDocumentRootsVisible(FindObjectsByType<EnemyCanvas>(FindObjectsInactive.Include, FindObjectsSortMode.None), !isHidden);
        LevelUpButton[] actions = FindObjectsByType<LevelUpButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (LevelUpButton action in actions)
            if (isHidden) action.CloseMenu();
        SetDocumentRootsVisible(actions, !isHidden);
    }

    static void SetDocumentRootsVisible<T>(T[] owners, bool visible) where T : MonoBehaviour
    {
        foreach (T owner in owners)
        {
            UIDocument document = owner.GetComponent<UIDocument>();
            VisualElement root = document?.rootVisualElement?.Q("root");
            ToolkitView.SetVisibility(root, visible);
        }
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
