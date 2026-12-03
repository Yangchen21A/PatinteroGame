using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Global error handling (module minimum requirement: "error handling and a stable build").
///  - Any uncaught exception or logged error is appended to error_log.txt in the app's private
///    storage (capped at 64 KB, no personal data, never sent anywhere) for defect reports.
///  - For exceptions, the player sees a short friendly message instead of a silent failure,
///    and the save is flushed so progress is not lost.
/// </summary>
public static class ErrorHandler
{
    private const long MaxLogBytes = 64 * 1024;
    private static bool busy;

    public static string UserMessage { get; private set; }
    public static float ShowUntil { get; private set; }
    public static bool HasMessage => UserMessage != null && Time.unscaledTime < ShowUntil;
    public static string LogPath => Path.Combine(Application.persistentDataPath, "error_log.txt");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        UserMessage = null;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
    }

    private static void OnLog(string message, string stackTrace, LogType type)
    {
        if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
        if (busy) return; // never recurse if writing the log itself fails
        busy = true;
        try
        {
            AppendToLog($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {type}: {message}\n{stackTrace}\n");
            if (type == LogType.Exception)
            {
                UserMessage = "Oops, something went wrong. Your progress is saved. (Details in error_log.txt)";
                ShowUntil = Time.unscaledTime + 4f;
                try { GameServices.Save.Save(); } catch { /* already logging an error */ }
            }
        }
        catch { /* error handling must never throw */ }
        finally { busy = false; }
    }

    private static void AppendToLog(string entry)
    {
        string path = LogPath;
        if (File.Exists(path) && new FileInfo(path).Length > MaxLogBytes)
        {
            string text = File.ReadAllText(path);
            File.WriteAllText(path, text.Substring(text.Length / 2)); // keep the newest half
        }
        File.AppendAllText(path, entry);
    }
}
