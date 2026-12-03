using UnityEngine;

/// <summary>
/// Single place that owns the save system and settings for the running game.
/// Created on first use; loads the save from Application.persistentDataPath.
/// </summary>
public static class GameServices
{
    private static SaveSystem save;

    public static SaveSystem Save
    {
        get
        {
            if (save == null)
            {
                // The device identifier is used only as HMAC key material; it is never stored or sent.
                save = new SaveSystem(Application.persistentDataPath, SystemInfo.deviceUniqueIdentifier);
                save.Load();
                ApplySettings();
            }
            return save;
        }
    }

    public static GameSettings Settings => Save.Data.settings;

    public static void ApplySettings()
    {
        var s = save.Data.settings;
        AudioListener.volume = s.volume;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = s.targetFps;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => save = null; // supports Enter Play Mode without domain reload
}
