using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;

// Flags enum to allow multiple category selection in inspector
[Flags]
public enum LogCategories
{
    None = 0,
    SaveSystem = 1 << 0,
    Level = 1 << 1,
    UI = 1 << 2,
    Gameplay = 1 << 3,
    SceneLoading = 1 << 4,
    Audio = 1 << 5,
    Physics = 1 << 6,
    Blackboard = 1 << 7,
    Input = 1 << 8,

    // Add more categories as needed
    All = ~0
}


public enum LogLevel
{
    Verbose, //Verbose is used for debugging purposes
    Info, //Info is used for general information
    Warning, //Warning is used for non-critical issues
    Error, //Error is used for important issues
    Critical //Critical is used for issues that require immediate attention
}

[CreateAssetMenu(fileName = "Logger", menuName = "Logging/Logger", order = 1)]
public class CustomLogger : ScriptableObject
{
    [Serializable]
    public class LoggerSettings
    {
        [Header("Allowed Categories")] [SerializeField]
        private LogCategories allowedCategories =
            LogCategories.All;

        [Header("Log Settings")] public bool enableConsoleLogging = true;
        public bool enableFileLogging = false;
        public LogLevel minimumLogLevel = LogLevel.Info;

        public bool IsCategoryAllowed(LogCategories category)
        {
            return (allowedCategories & category) == category;
        }
    }

    [SerializeField] private LoggerSettings settings;

    public void Log(LogCategories category, LogLevel level, string message,
        UnityEngine.Object context = null)
    {
        // Check if category is allowed
        if (!settings.IsCategoryAllowed(category))
            return;

        // Check log level
        if (level < settings.minimumLogLevel)
            return;

        // Prepare the log message
        string formattedMessage = $"[{category}][{level}] {message}";

        // Console logging
        if (settings.enableConsoleLogging)
        {
            switch (level)
            {
                case LogLevel.Verbose:
                    Debug.Log(formattedMessage, context);
                    break;
                case LogLevel.Info:
                    Debug.Log(formattedMessage, context);
                    break;
                case LogLevel.Warning:
                    Debug.LogWarning(formattedMessage, context);
                    break;
                case LogLevel.Error:
                    Debug.LogError(formattedMessage, context);
                    break;
                case LogLevel.Critical:
                    Debug.LogError($"CRITICAL: {formattedMessage}", context);
                    break;
            }
        }

        // File logging
        if (settings.enableFileLogging)
        {
            WriteToFile(formattedMessage);
        }
    }

    private void WriteToFile(string message)
    {
        string logPath = Application.persistentDataPath + "/game.log";
        System.IO.File.AppendAllText(logPath, $"{DateTime.Now}: {message}\n");
    }

    public void Verbose(LogCategories category, string message, UnityEngine.Object context = null)
    {
        Log(category, LogLevel.Verbose, message, context);
    }

    public void Info(LogCategories category, string message, UnityEngine.Object context = null)
    {
        Log(category, LogLevel.Info, message, context);
    }

    public void Warning(LogCategories category, string message, UnityEngine.Object context = null)
    {
        Log(category, LogLevel.Warning, message, context);
    }

    public void Error(LogCategories category, string message, UnityEngine.Object context = null)
    {
        Log(category, LogLevel.Error, message, context);
    }

    public void Critical(LogCategories category, string message, UnityEngine.Object context = null)
    {
        Log(category, LogLevel.Critical, message, context);
    }
}