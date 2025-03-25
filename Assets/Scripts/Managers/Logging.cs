using UnityEngine;

public class Logging : MonoBehaviour
{
    #region Singleton
    public static Logging Instance;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    #endregion

    [SerializeField] private bool _isLoggingEnabled = true;

    public void Log(string message)
    {
        if (!_isLoggingEnabled)
            return;

        Debug.Log(message);
    }
}
