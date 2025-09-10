using UnityEngine;

public class GameSettings : MonoBehaviour
{
    #region Singleton
    public static GameSettings Instance;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    #endregion

    public bool isInHiding = false;

    private void Start()
    {
        Initialize();
    }

    private void Initialize()
    {
        EventBus.Subscribe(GameEvent.ToggleGameVisibility, (obj) => ToggleCharacterVisibility());
    }

    private void Deinitialize()
    {

    }

    void ToggleCharacterVisibility()
    {
        isInHiding = !isInHiding;
    }
}
