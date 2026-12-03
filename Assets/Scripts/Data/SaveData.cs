using System;
using System.Collections.Generic;

// Week 13 (PT5): everything the game stores about players lives in these classes.
// Nothing here is sent over a network. See Docs/Week13 for the data inventory.

[Serializable]
public class SaveData
{
    public int version = SaveSystem.CurrentVersion;
    public string activeProfileId = "";
    public List<PlayerProfile> profiles = new List<PlayerProfile>();
    public GameSettings settings = new GameSettings();
}

[Serializable]
public class PlayerProfile
{
    public string id = "";            // random GUID, never shown to the player
    public string displayName = "";   // nickname chosen by the player (validated)
    public long createdUtcTicks;
    public int gamesPlayed;
    public int wins;
    public int bestScore;
    public float bestWinSeconds;      // 0 = never won
    public List<RunRecord> recentRuns = new List<RunRecord>();
}

[Serializable]
public class RunRecord
{
    public int score;
    public bool won;
    public float seconds;
    public long utcTicks;
}

public enum Difficulty { Easy = 0, Normal = 1, Hard = 2 }

// Week 14 (PT6): usability and accessibility settings.
[Serializable]
public class GameSettings
{
    public float volume = 0.8f;
    public bool haptics = true;
    public float textScale = 1f;          // 0.8 .. 1.6
    public bool highContrast = false;     // solid panels behind all text
    public bool dangerRings = true;       // shows each tagger's tag range
    public bool colorblindTaggers = false;// yellow taggers instead of red
    public int difficulty = (int)Difficulty.Normal;
    public bool leftHandedPause = false;  // pause button on the left
    public bool botTeammate = true;       // AI teammate that lures taggers away (assist option)

    // Week 16 (SA6): developer / performance options.
    public int targetFps = 60;
    public bool showPerfOverlay = false;
    public bool optimizedHud = true;

    public void Sanitize()
    {
        volume = Clamp(volume, 0f, 1f);
        textScale = Clamp(textScale, 0.8f, 1.6f);
        if (difficulty < 0 || difficulty > 2) difficulty = (int)Difficulty.Normal;
        if (targetFps != 30 && targetFps != 60) targetFps = 60;
    }

    private static float Clamp(float v, float min, float max) =>
        float.IsNaN(v) ? min : (v < min ? min : (v > max ? max : v));
}
