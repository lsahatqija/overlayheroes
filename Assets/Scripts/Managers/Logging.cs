using UnityEngine;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

[Service]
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
    [SerializeField] private LoggingLevel _loggingLevel = LoggingLevel.Info;

    public void Log(string message, LoggingLevel messageLevel = LoggingLevel.Info)
    {
        if (!_isLoggingEnabled)
            return;

        if (messageLevel > _loggingLevel)
            return;

#if UNITY_EDITOR
        string colorHex = ColorUtility.ToHtmlStringRGBA(EditorMessageColor(messageLevel));
        Debug.Log($"<color=#{colorHex}>{message}</color>");
#endif
    }

    Color EditorMessageColor(LoggingLevel level)
    {
        Color color = Color.white;

        switch (level)
        {
            case LoggingLevel.Error:
                color = Color.red;
                break;
            case LoggingLevel.Warning:
                color = Color.yellow;
                break;
            case LoggingLevel.Info:
                color = Color.white;
                break;
            case LoggingLevel.Verbose:
                color = Color.gray;
                break;
        }

        return color;
    }
}

public enum LoggingLevel
{
    None,
    Error,
    Warning,
    Info,
    Verbose
}
}
