using System.IO;
using NUnit.Framework;

// Week 13 (PT5) security tests + Week 15 (AS3) negative / boundary tests for the save service.
public class SaveSystemTests
{
    private string dir;

    [SetUp]
    public void SetUp()
    {
        dir = Path.Combine(Path.GetTempPath(), "PatinteroSaveTests_" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
    }

    private SaveSystem NewSave(string device = "device-A")
    {
        var s = new SaveSystem(dir, device);
        s.Load();
        return s;
    }

    [Test]
    public void FirstLaunch_IsNewSave()
    {
        Assert.AreEqual(SaveSystem.LoadStatus.NewSave, NewSave().Status);
    }

    [Test]
    public void CreateProfile_SavesAndReloads()
    {
        var s = NewSave();
        Assert.IsTrue(s.TryCreateProfile("Juan", out var p, out _));
        s.RecordRun(4, false, 30f);

        var reloaded = NewSave();
        Assert.AreEqual(SaveSystem.LoadStatus.Loaded, reloaded.Status);
        Assert.AreEqual("Juan", reloaded.ActiveProfile.displayName);
        Assert.AreEqual(4, reloaded.ActiveProfile.bestScore);
        Assert.AreEqual(p.id, reloaded.ActiveProfile.id);
    }

    [Test]
    public void DuplicateName_IsRejected_CaseInsensitive()
    {
        var s = NewSave();
        s.TryCreateProfile("Juan", out _, out _);
        Assert.IsFalse(s.TryCreateProfile("JUAN", out _, out string error));
        StringAssert.Contains("already", error);
    }

    [Test]
    public void ProfileLimit_IsEnforced()
    {
        var s = NewSave();
        for (int i = 0; i < SaveSystem.MaxProfiles; i++)
            Assert.IsTrue(s.TryCreateProfile("Player" + i, out _, out _));
        Assert.IsFalse(s.TryCreateProfile("OneTooMany", out _, out string error));
        Assert.IsNotNull(error);
    }

    [Test]
    public void EditedSaveFile_IsDetected_AndBackupRestored()
    {
        var s = NewSave();
        s.TryCreateProfile("Juan", out _, out _);   // save #1
        s.RecordRun(2, false, 10f);                 // save #2 (backup now holds #1)

        // Attacker edits the score in the main file.
        string text = File.ReadAllText(s.MainPath);
        File.WriteAllText(s.MainPath, text.Replace("bestScore\\\":2", "bestScore\\\":999"));

        var reloaded = NewSave();
        Assert.AreEqual(SaveSystem.LoadStatus.RecoveredFromBackup, reloaded.Status);
        Assert.AreNotEqual(999, reloaded.ActiveProfile.bestScore);
        Assert.IsNotNull(reloaded.LastError);
    }

    [Test]
    public void GarbageFiles_ResetSafely_AndKeepCorruptCopy()
    {
        var s = NewSave();
        s.TryCreateProfile("Juan", out _, out _);
        File.WriteAllText(s.MainPath, "not json at all {{{");
        File.WriteAllText(s.MainPath + ".bak", "");

        var reloaded = NewSave();
        Assert.AreEqual(SaveSystem.LoadStatus.ResetAfterCorruption, reloaded.Status);
        Assert.AreEqual(0, reloaded.Profiles.Count);
        Assert.IsTrue(Directory.GetFiles(dir, "*.corrupt-*").Length == 1, "bad file is kept, not deleted");
    }

    [Test]
    public void SaveCopiedFromAnotherDevice_IsRejected()
    {
        var a = NewSave("device-A");
        a.TryCreateProfile("Juan", out _, out _);
        File.Delete(a.MainPath + ".bak");

        var b = NewSave("device-B");
        Assert.AreEqual(SaveSystem.LoadStatus.ResetAfterCorruption, b.Status);
    }

    [Test]
    public void DeleteActiveProfile_SignsOut()
    {
        var s = NewSave();
        s.TryCreateProfile("Juan", out var p, out _);
        Assert.IsTrue(s.DeleteProfile(p.id));
        Assert.IsNull(s.ActiveProfile);
        Assert.IsFalse(s.SelectProfile(p.id), "deleted profile can no longer be selected");
    }

    [Test]
    public void SelectUnknownId_IsRefused()
    {
        var s = NewSave();
        s.TryCreateProfile("Juan", out _, out _);
        Assert.IsFalse(s.SelectProfile("not-a-real-id"));
        Assert.AreEqual("Juan", s.ActiveProfile.displayName);
    }

    [Test]
    public void RecordRun_TracksBestAndFastestWin()
    {
        var s = NewSave();
        s.TryCreateProfile("Juan", out _, out _);
        Assert.IsTrue(s.RecordRun(3, false, 20f));
        Assert.IsFalse(s.RecordRun(2, false, 20f));
        Assert.IsTrue(s.RecordRun(6, true, 50f));
        Assert.IsTrue(s.RecordRun(6, true, 40f), "faster win is a new best");
        var p = s.ActiveProfile;
        Assert.AreEqual(6, p.bestScore);
        Assert.AreEqual(40f, p.bestWinSeconds, 0.001f);
        Assert.AreEqual(4, p.gamesPlayed);
        Assert.AreEqual(2, p.wins);
    }

    [Test]
    public void RecentRuns_AreCapped()
    {
        var s = NewSave();
        s.TryCreateProfile("Juan", out _, out _);
        for (int i = 0; i < SaveSystem.MaxRecentRuns + 5; i++) s.RecordRun(1, false, 1f);
        Assert.AreEqual(SaveSystem.MaxRecentRuns, s.ActiveProfile.recentRuns.Count);
    }

    [Test]
    public void RecordRun_WithoutProfile_DoesNothing()
    {
        var s = NewSave();
        Assert.IsFalse(s.RecordRun(5, true, 10f));
    }

    [Test]
    public void ResetStats_KeepsNickname()
    {
        var s = NewSave();
        s.TryCreateProfile("Juan", out _, out _);
        s.RecordRun(5, false, 10f);
        s.ResetActiveProfileStats();
        Assert.AreEqual("Juan", s.ActiveProfile.displayName);
        Assert.AreEqual(0, s.ActiveProfile.bestScore);
        Assert.AreEqual(0, s.ActiveProfile.gamesPlayed);
    }

    [Test]
    public void OutOfRangeSettings_AreSanitized()
    {
        var settings = new GameSettings { volume = 5f, textScale = 0.1f, difficulty = 9, targetFps = 999 };
        settings.Sanitize();
        Assert.AreEqual(1f, settings.volume);
        Assert.AreEqual(0.8f, settings.textScale, 0.0001f);
        Assert.AreEqual((int)Difficulty.Normal, settings.difficulty);
        Assert.AreEqual(60, settings.targetFps);
    }
}
