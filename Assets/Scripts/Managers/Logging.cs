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
    [SerializeField] private LoggingLevel _loggingLevel = LoggingLevel.Medium;

    public void Log(string message, LoggingLevel messageLevel = LoggingLevel.Medium)
    {
        if (!_isLoggingEnabled)
            return;

        if (messageLevel > _loggingLevel)
            return;

        Debug.Log(message);
    }
}

public enum LoggingLevel
{
    None,
    Minimal,
    Medium,
    Verbose
}