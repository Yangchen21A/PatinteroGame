using UnityEngine;

/// <summary>Week 14: optional vibration feedback, respecting the player's setting.</summary>
public static class Haptics
{
    public static void Buzz()
    {
        if (!GameServices.Settings.haptics) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }
}
