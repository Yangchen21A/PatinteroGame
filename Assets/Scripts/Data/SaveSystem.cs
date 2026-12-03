using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>
/// Week 13 (PT5): local player-profile service with a protected save file.
///
/// Identity model: local profiles (no account, no network). Patintero Pixel Adventure is an
/// offline single-player game, so a local profile is proportionate: no passwords, emails or
/// real names are collected, and nothing leaves the device.
///
/// Protection:
///  - The save is wrapped in an envelope with an HMAC-SHA256 signature. Edited or corrupted
///    files are detected and rejected instead of being trusted.
///  - The HMAC key is derived from a per-device value supplied at runtime
///    (SystemInfo.deviceUniqueIdentifier); it is never written to disk or to the repository.
///    This stops casual editing/copying of saves between devices; it is not strong protection
///    against someone who decompiles the game (documented as a known limitation).
///  - Writes are atomic (temp file then swap) and the previous good save is kept as a backup.
///  - If the main file is bad, the backup is tried; if that is also bad, the game starts fresh
///    and keeps the bad file renamed for inspection, so nothing is silently deleted.
///
/// Authorization: each profile's records are only changed through the active profile; a profile
/// can only be selected by its id from this device's own save file.
/// </summary>
public class SaveSystem
{
    public const int CurrentVersion = 1;
    public const int MaxProfiles = 5;
    public const int MaxRecentRuns = 10;
    public const string FileName = "patintero_save.json";

    public enum LoadStatus { NotLoaded, NewSave, Loaded, RecoveredFromBackup, ResetAfterCorruption }

    [Serializable]
    private class Envelope
    {
        public int format = 1;
        public string payload;
        public string mac;
    }

    private const string AppSalt = "PatinteroPixelAdventure.SaveIntegrity.v1";

    private readonly string mainPath;
    private readonly string backupPath;
    private readonly string tempPath;
    private readonly byte[] key;

    public SaveData Data { get; private set; } = new SaveData();
    public LoadStatus Status { get; private set; } = LoadStatus.NotLoaded;
    /// <summary>Last problem as a player-friendly message (null if none).</summary>
    public string LastError { get; private set; }
    public string MainPath => mainPath;

    public SaveSystem(string directory, string deviceKeyMaterial)
    {
        if (string.IsNullOrEmpty(directory)) throw new ArgumentException("directory");
        Directory.CreateDirectory(directory);
        mainPath = Path.Combine(directory, FileName);
        backupPath = mainPath + ".bak";
        tempPath = mainPath + ".tmp";

        using (var sha = SHA256.Create())
            key = sha.ComputeHash(Encoding.UTF8.GetBytes(AppSalt + "|" + (deviceKeyMaterial ?? "")));
    }

    // ---------------- Load / Save ----------------

    public LoadStatus Load()
    {
        LastError = null;

        if (!File.Exists(mainPath) && !File.Exists(backupPath))
        {
            Data = new SaveData();
            return Status = LoadStatus.NewSave;
        }

        if (TryReadFile(mainPath, out SaveData data))
        {
            Data = data;
            return Status = LoadStatus.Loaded;
        }

        if (TryReadFile(backupPath, out data))
        {
            Data = data;
            LastError = "Your save file was damaged, so the last backup was restored.";
            Save(); // rewrite a good main file
            return Status = LoadStatus.RecoveredFromBackup;
        }

        // Keep the unreadable file for inspection, then start fresh.
        try
        {
            if (File.Exists(mainPath))
                File.Move(mainPath, mainPath + ".corrupt-" + DateTime.UtcNow.Ticks);
        }
        catch (Exception e) { Debug.LogWarning("SaveSystem: could not keep corrupt file: " + e.Message); }

        Data = new SaveData();
        LastError = "Your save file could not be read, so a new one was started.";
        return Status = LoadStatus.ResetAfterCorruption;
    }

    public bool Save()
    {
        try
        {
            Data.version = CurrentVersion;
            string payload = JsonUtility.ToJson(Data);
            var env = new Envelope { payload = payload, mac = Sign(payload) };
            File.WriteAllText(tempPath, JsonUtility.ToJson(env), Encoding.UTF8);

            if (File.Exists(mainPath))
            {
                File.Copy(mainPath, backupPath, true);
                File.Delete(mainPath);
            }
            File.Move(tempPath, mainPath);
            return true;
        }
        catch (Exception e)
        {
            LastError = "Progress could not be saved (storage full or unavailable).";
            Debug.LogWarning("SaveSystem: save failed: " + e.Message);
            return false;
        }
    }

    private bool TryReadFile(string path, out SaveData data)
    {
        data = null;
        try
        {
            if (!File.Exists(path)) return false;
            var env = JsonUtility.FromJson<Envelope>(File.ReadAllText(path, Encoding.UTF8));
            if (env == null || string.IsNullOrEmpty(env.payload) || string.IsNullOrEmpty(env.mac)) return false;
            if (!FixedTimeEquals(env.mac, Sign(env.payload)))
            {
                Debug.LogWarning($"SaveSystem: signature mismatch in {Path.GetFileName(path)} (edited, corrupted or from another device).");
                return false;
            }
            data = JsonUtility.FromJson<SaveData>(env.payload);
            if (data == null || data.version > CurrentVersion) return false;
            Sanitize(data);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"SaveSystem: could not read {Path.GetFileName(path)}: {e.Message}");
            return false;
        }
    }

    /// <summary>Defensive clean-up: never trust values read from disk.</summary>
    private static void Sanitize(SaveData d)
    {
        if (d.settings == null) d.settings = new GameSettings();
        d.settings.Sanitize();
        if (d.profiles == null) d.profiles = new List<PlayerProfile>();

        var seen = new HashSet<string>();
        d.profiles.RemoveAll(p =>
            p == null || string.IsNullOrEmpty(p.id) || !seen.Add(p.id) ||
            !ProfileValidator.TryValidateName(p.displayName, out _, out _));
        if (d.profiles.Count > MaxProfiles) d.profiles.RemoveRange(MaxProfiles, d.profiles.Count - MaxProfiles);

        foreach (var p in d.profiles)
        {
            p.gamesPlayed = Math.Max(0, p.gamesPlayed);
            p.wins = Math.Max(0, Math.Min(p.wins, p.gamesPlayed));
            p.bestScore = Math.Max(0, p.bestScore);
            if (p.bestWinSeconds < 0 || float.IsNaN(p.bestWinSeconds)) p.bestWinSeconds = 0;
            if (p.recentRuns == null) p.recentRuns = new List<RunRecord>();
        }

        if (d.profiles.Find(p => p.id == d.activeProfileId) == null) d.activeProfileId = "";
    }

    private string Sign(string payload)
    {
        using (var hmac = new HMACSHA256(key))
            return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload)));
    }

    private static bool FixedTimeEquals(string a, string b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        int diff = 0;
        for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
        return diff == 0;
    }

    // ---------------- Profiles ----------------

    public PlayerProfile ActiveProfile => Data.profiles.Find(p => p.id == Data.activeProfileId);
    public IReadOnlyList<PlayerProfile> Profiles => Data.profiles;

    public bool TryCreateProfile(string rawName, out PlayerProfile profile, out string error)
    {
        profile = null;
        if (Data.profiles.Count >= MaxProfiles)
        {
            error = $"Only {MaxProfiles} players can be saved on this device. Delete one first.";
            return false;
        }
        if (!ProfileValidator.TryValidateName(rawName, out string clean, out error)) return false;
        if (Data.profiles.Exists(p => string.Equals(p.displayName, clean, StringComparison.OrdinalIgnoreCase)))
        {
            error = $"The name '{clean}' is already used on this device.";
            return false;
        }

        profile = new PlayerProfile
        {
            id = Guid.NewGuid().ToString("N"),
            displayName = clean,
            createdUtcTicks = DateTime.UtcNow.Ticks
        };
        Data.profiles.Add(profile);
        Data.activeProfileId = profile.id;
        Save();
        return true;
    }

    public bool SelectProfile(string id)
    {
        if (Data.profiles.Find(p => p.id == id) == null) return false;
        Data.activeProfileId = id;
        Save();
        return true;
    }

    public void SignOut()
    {
        Data.activeProfileId = "";
        Save();
    }

    public bool DeleteProfile(string id)
    {
        int removed = Data.profiles.RemoveAll(p => p.id == id);
        if (removed == 0) return false;
        if (Data.activeProfileId == id) Data.activeProfileId = "";
        Save();
        return true;
    }

    /// <summary>Clears the active player's statistics but keeps the nickname.</summary>
    public bool ResetActiveProfileStats()
    {
        var p = ActiveProfile;
        if (p == null) return false;
        p.gamesPlayed = p.wins = p.bestScore = 0;
        p.bestWinSeconds = 0;
        p.recentRuns.Clear();
        Save();
        return true;
    }

    /// <summary>Records a finished run for the active player. Returns true if it is a new best.</summary>
    public bool RecordRun(int score, bool won, float seconds)
    {
        var p = ActiveProfile;
        if (p == null) return false;

        bool newBest = score > p.bestScore || (won && (p.bestWinSeconds <= 0 || seconds < p.bestWinSeconds));
        p.gamesPlayed++;
        if (won)
        {
            p.wins++;
            if (p.bestWinSeconds <= 0 || seconds < p.bestWinSeconds) p.bestWinSeconds = seconds;
        }
        if (score > p.bestScore) p.bestScore = score;

        p.recentRuns.Insert(0, new RunRecord { score = score, won = won, seconds = seconds, utcTicks = DateTime.UtcNow.Ticks });
        if (p.recentRuns.Count > MaxRecentRuns) p.recentRuns.RemoveRange(MaxRecentRuns, p.recentRuns.Count - MaxRecentRuns);

        Save();
        return newBest;
    }

    /// <summary>Local (this device) leaderboard: best score, then fastest win.</summary>
    public List<PlayerProfile> Leaderboard()
    {
        var list = new List<PlayerProfile>(Data.profiles);
        list.Sort((a, b) =>
        {
            int c = b.bestScore.CompareTo(a.bestScore);
            if (c != 0) return c;
            float ta = a.bestWinSeconds <= 0 ? float.MaxValue : a.bestWinSeconds;
            float tb = b.bestWinSeconds <= 0 ? float.MaxValue : b.bestWinSeconds;
            return ta.CompareTo(tb);
        });
        return list;
    }
}
