using System;
using Unity.Profiling;
using UnityEngine;

/// <summary>
/// All screens of the game, drawn with Unity's immediate-mode GUI (no scene setup needed):
/// player select / create (Week 13), main menu, how to play, settings with accessibility
/// options (Week 14), leaderboard, credits (Week 17), in-game HUD, pause and results.
///
/// Usability rules used here (Week 14):
///  - Buttons are at least 48 dp tall (Android touch-target guidance).
///  - Text size is adjustable; High-contrast mode puts solid panels behind all text.
///  - Everything stays inside Screen.safeArea (phone notches / rounded corners).
///  - Every sound has a text equivalent on screen.
/// </summary>
public class GameUI : MonoBehaviour
{
    private enum Screen2 { ProfileSelect, MainMenu, HowToPlay, Settings, Leaderboard, Credits, Online, OnlineHost, OnlineJoin }
    private string joinAddress = "";

    private Screen2 screen = Screen2.ProfileSelect;
    private Screen2 settingsReturn = Screen2.MainMenu;
    private bool settingsFromPause;
    private string newName = "";
    private string formError;
    private string confirmText;
    private Action confirmAction;
    private Vector2 scroll;
    private int tipIndex;
    private string saveNotice;

    private GameManager gm;
    private GUIStyle label, title, center, button, hud, field, small;
    private Texture2D panelTex, solidTex;
    private float unit;

    // Week 16: HUD text is cached and rebuilt only when the values change (see SA6).
    private static readonly ProfilerMarker HudMarker = new ProfilerMarker("Patintero.DrawHUD");
    private int cachedScore = -1, cachedLives = -1, cachedPointsToWin = -1, cachedSeconds = -1;
    private bool cachedHeading;
    private string hudScore, hudLives, hudGoal, hudTime;

    private static readonly string[] ThemeTips =
    {
        "Patintero (also called Harang Taga) is a Filipino street game usually played at night under the streetlights.",
        "In Patintero the taggers may only move along their lines - use that to your advantage!",
        "The centre-line tagger (the 'patotot') can chase you up and down the middle of the court.",
        "Kids traditionally drew the court with water or chalk on the street or in the yard.",
        "Patintero teaches timing and teamwork: wait for a gap, then dash!"
    };

    private void Start()
    {
        gm = GameManager.Instance;
        tipIndex = UnityEngine.Random.Range(0, ThemeTips.Length);
        var save = GameServices.Save;
        saveNotice = save.LastError;
        screen = save.ActiveProfile != null ? Screen2.MainMenu : Screen2.ProfileSelect;
    }

    private GameSettings S => GameServices.Settings;
    private float Dp(float v) => v * (UnityEngine.Screen.dpi > 0 ? UnityEngine.Screen.dpi / 160f : 1f);
    private float ButtonHeight => Mathf.Max(unit * 2.2f, Dp(48));

    private Rect Safe
    {
        get
        {
            Rect s = UnityEngine.Screen.safeArea; // y up -> convert to GUI (y down)
            return new Rect(s.x, UnityEngine.Screen.height - s.yMax, s.width, s.height);
        }
    }

    private void SetupStyles()
    {
        unit = Mathf.Max(12f, UnityEngine.Screen.height / 30f) * S.textScale;
        if (label == null)
        {
            panelTex = MakeTex(new Color(0f, 0f, 0f, 0.6f));
            solidTex = MakeTex(new Color(0f, 0f, 0f, 0.92f));
            label = new GUIStyle(GUI.skin.label) { wordWrap = true };
            title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            center = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            small = new GUIStyle(GUI.skin.label) { wordWrap = true };
            hud = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            button = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
            field = new GUIStyle(GUI.skin.textField) { alignment = TextAnchor.MiddleLeft };
        }
        int f = Mathf.RoundToInt(unit);
        label.fontSize = center.fontSize = hud.fontSize = button.fontSize = field.fontSize = f;
        small.fontSize = Mathf.RoundToInt(unit * 0.8f);
        title.fontSize = f * 2;
        Color text = Color.white;
        label.normal.textColor = center.normal.textColor = small.normal.textColor = hud.normal.textColor = title.normal.textColor = text;
    }

    private void OnGUI()
    {
        if (gm == null) return;
        SetupStyles();

        // The joystick must not start on top of the HUD bar / pause button.
        if (TouchJoystick.Instance != null)
            TouchJoystick.Instance.blockedRect = new Rect(0, 0, UnityEngine.Screen.width, Safe.y + ButtonHeight + unit);

        // Settings opened from pause, but the game was resumed (Esc / Back): save and close them.
        if (settingsFromPause && gm.state != GameManager.State.Paused) CloseSettings();

        if (confirmAction != null) { DrawConfirm(); return; }

        switch (gm.state)
        {
            case GameManager.State.Menu: DrawMenus(); break;
            case GameManager.State.Ready: DrawHud(false); DrawReady(); break;
            case GameManager.State.Playing: DrawHud(true); DrawFlash(); break;
            case GameManager.State.Paused:
                if (settingsFromPause) DrawSettings();
                else { DrawHud(false); DrawPause(); }
                break;
            case GameManager.State.Won:
            case GameManager.State.Lost: DrawHud(false); DrawResults(); break;
        }

        DrawErrorToast();
    }

    private void DrawErrorToast()
    {
        if (!ErrorHandler.HasMessage) return;
        Rect safe = Safe;
        var r = new Rect(safe.x + unit, safe.yMax - unit * 3.5f, safe.width - unit * 2, unit * 2.8f);
        if (Event.current.type == EventType.Repaint) GUI.DrawTexture(r, solidTex);
        GUI.Label(r, ErrorHandler.UserMessage, center);
    }

    // ---------------- Menus ----------------

    private void DrawMenus()
    {
        switch (screen)
        {
            case Screen2.ProfileSelect: DrawProfileSelect(); break;
            case Screen2.MainMenu: DrawMainMenu(); break;
            case Screen2.HowToPlay: DrawHowToPlay(); break;
            case Screen2.Settings: DrawSettings(); break;
            case Screen2.Leaderboard: DrawLeaderboard(); break;
            case Screen2.Credits: DrawCredits(); break;
            case Screen2.Online: DrawOnline(); break;
            case Screen2.OnlineHost: DrawOnlineHost(); break;
            case Screen2.OnlineJoin: DrawOnlineJoin(); break;
        }

        // Esc / Android Back. Checked on one event type so it runs once per frame.
        if (Event.current.type == EventType.Repaint && Input.GetKeyDown(KeyCode.Escape))
        {
            if (screen == Screen2.Settings) CloseSettings();
            else if (screen == Screen2.OnlineHost || screen == Screen2.OnlineJoin) { NetSession.Instance?.Stop(null); Go(Screen2.Online); }
            else if (screen != Screen2.MainMenu && screen != Screen2.ProfileSelect) Go(Screen2.MainMenu);
        }
    }

    private void BeginPanel(float widthFraction = 0.7f, float heightFraction = 0.9f)
    {
        Rect safe = Safe;
        float w = Mathf.Min(safe.width * 0.95f, Mathf.Max(unit * 22f, safe.width * widthFraction));
        float h = safe.height * heightFraction;
        var r = new Rect(safe.x + (safe.width - w) / 2f, safe.y + (safe.height - h) / 2f, w, h);
        GUI.DrawTexture(r, S.highContrast ? solidTex : panelTex);
        GUILayout.BeginArea(new Rect(r.x + unit, r.y + unit * 0.5f, r.width - unit * 2, r.height - unit));
        scroll = GUILayout.BeginScrollView(scroll);
    }

    private void EndPanel()
    {
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private bool Button(string text)
    {
        bool pressed = GUILayout.Button(text, button, GUILayout.Height(ButtonHeight));
        if (pressed) Sfx.Play(Sfx.Sound.Click);
        return pressed;
    }

    private void Space() => GUILayout.Space(unit * 0.5f);

    private void DrawProfileSelect()
    {
        var save = GameServices.Save;
        BeginPanel();
        GUILayout.Label("PATINTERO", title);
        GUILayout.Label("Pixel Adventure", center);
        if (!string.IsNullOrEmpty(saveNotice)) GUILayout.Label("! " + saveNotice, small);
        Space();

        if (save.Profiles.Count > 0)
        {
            GUILayout.Label("Who is playing?", label);
            foreach (var p in save.Profiles.ToArrayCopy())
            {
                GUILayout.BeginHorizontal();
                if (Button($"{p.displayName}   (best {p.bestScore})"))
                {
                    save.SelectProfile(p.id);
                    screen = Screen2.MainMenu;
                }
                if (GUILayout.Button("Delete", button, GUILayout.Height(ButtonHeight), GUILayout.Width(unit * 6)))
                {
                    var id = p.id;
                    Confirm($"Delete player '{p.displayName}' and all of their scores?\nThis cannot be undone.",
                        () => save.DeleteProfile(id));
                }
                GUILayout.EndHorizontal();
            }
            Space();
        }

        GUILayout.Label("New player - type a nickname (not your real name):", label);
        GUI.SetNextControlName("NameField");
        newName = GUILayout.TextField(newName ?? "", ProfileValidator.MaxLength + 8, field, GUILayout.Height(ButtonHeight));
        GUILayout.Label($"{ProfileValidator.MinLength}-{ProfileValidator.MaxLength} letters, numbers, space, _ or -", small);
        if (!string.IsNullOrEmpty(formError)) GUILayout.Label("! " + formError, label);

        bool enter = Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return
                     && GUI.GetNameOfFocusedControl() == "NameField";
        if (Button("Create player") || enter)
        {
            if (save.TryCreateProfile(newName, out _, out formError))
            {
                newName = "";
                formError = null;
                screen = Screen2.MainMenu;
            }
            else if (!string.IsNullOrEmpty(save.LastError)) formError = save.LastError;
        }
        GUILayout.Label("Your nickname and scores are stored only on this device.", small);
        EndPanel();
    }

    private void DrawMainMenu()
    {
        var p = GameServices.Save.ActiveProfile;
        if (p == null) { screen = Screen2.ProfileSelect; return; }

        BeginPanel();
        GUILayout.Label("PATINTERO", title);
        GUILayout.Label($"Hi, {p.displayName}!   Best score: {p.bestScore}   Wins: {p.wins}/{p.gamesPlayed}", center);
        if (!string.IsNullOrEmpty(GameServices.Save.LastError)) GUILayout.Label("! " + GameServices.Save.LastError, small);
        if (!string.IsNullOrEmpty(gm.OnlineNotice)) GUILayout.Label("! " + gm.OnlineNotice, center);
        Space();
        if (Button("PLAY (1 player)")) { gm.OnlineNotice = null; gm.StartRun(false); }
        if (Button("2 PLAYERS on this phone: Runner vs Tagger")) { gm.OnlineNotice = null; gm.StartRun(true); }
        if (Button("ONLINE: 2 phones (same Wi-Fi)")) { gm.OnlineNotice = null; Go(Screen2.Online); }
        if (Button("How to play")) Go(Screen2.HowToPlay);
        if (Button("Leaderboard")) Go(Screen2.Leaderboard);
        if (Button("Settings")) { settingsReturn = Screen2.MainMenu; settingsFromPause = false; Go(Screen2.Settings); }
        if (Button("Credits")) Go(Screen2.Credits);
        if (Button("Change player")) { GameServices.Save.SignOut(); Go(Screen2.ProfileSelect); }
        Space();
        GUILayout.Label("Did you know? " + ThemeTips[tipIndex], small);
        GUILayout.Label("Version " + Application.version, small);
        EndPanel();
    }

    private void Go(Screen2 s)
    {
        screen = s;
        scroll = Vector2.zero;
    }

    // ---------------- Online (two phones) ----------------

    private void DrawOnline()
    {
        BeginPanel();
        GUILayout.Label("ONLINE: 2 PHONES", title);
        GUILayout.Label("Both phones must be on the SAME Wi-Fi (or one phone's hotspot). No internet or account needed.\n\n" +
                        "Phone 1 taps HOST and plays the RUNNER.\nPhone 2 taps JOIN and plays the TAGGER (drag left/right anywhere on the screen).", center);
        Space();
        if (Button("HOST: I am the RUNNER"))
        {
            var name = GameServices.Save.ActiveProfile?.displayName ?? "Runner";
            if (NetSession.Instance != null && NetSession.Instance.StartHost(name)) Go(Screen2.OnlineHost);
        }
        if (Button("JOIN: I am the TAGGER"))
        {
            if (NetSession.Instance != null && NetSession.Instance.StartBrowsing()) Go(Screen2.OnlineJoin);
        }
        var net = NetSession.Instance;
        if (net != null && !string.IsNullOrEmpty(net.Status)) GUILayout.Label("! " + net.Status, center);
        if (Button("Back")) Go(Screen2.MainMenu);
        EndPanel();
    }

    private void DrawOnlineHost()
    {
        var net = NetSession.Instance;
        if (net == null || net.CurrentRole != NetSession.Role.Host) { Go(string.IsNullOrEmpty(gm.OnlineNotice) ? Screen2.Online : Screen2.MainMenu); return; }

        BeginPanel();
        GUILayout.Label("HOSTING", title);
        GUILayout.Label(net.Status, center);
        Space();
        GUILayout.Label("On the other phone: ONLINE > JOIN, then pick this game:", center);
        GUILayout.Label($"{GameServices.Save.ActiveProfile?.displayName}   ({net.LocalAddress})", title);
        GUILayout.Label("If it doesn't appear, type this address on the other phone.", small);
        Space();
        if (Button("Cancel")) { net.Stop(null); Go(Screen2.Online); }
        EndPanel();
    }

    private void DrawOnlineJoin()
    {
        var net = NetSession.Instance;
        if (net == null || net.CurrentRole != NetSession.Role.Client) { Go(string.IsNullOrEmpty(gm.OnlineNotice) ? Screen2.Online : Screen2.MainMenu); return; }

        BeginPanel();
        GUILayout.Label("JOIN A GAME", title);
        GUILayout.Label(net.Status, center);
        Space();

        if (!net.Connecting)
        {
            if (net.Hosts.Count == 0) GUILayout.Label("No games found yet... (the other phone must tap HOST)", center);
            foreach (var h in net.Hosts)
                if (Button($"Join {h.name}  ({h.endPoint.Address})")) net.Connect(h.endPoint);

            Space();
            GUILayout.Label("Or type the address shown on the host phone:", label);
            GUILayout.BeginHorizontal();
            joinAddress = GUILayout.TextField(joinAddress, 15, field, GUILayout.Height(ButtonHeight), GUILayout.Width(unit * 12));
            if (GUILayout.Button("Join", button, GUILayout.Height(ButtonHeight)))
            {
                Sfx.Play(Sfx.Sound.Click);
                if (NetSession.TryParseAddress(joinAddress, out var ep)) net.Connect(ep);
                else formError = "That doesn't look like an address (example: 192.168.1.23).";
            }
            GUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(formError)) GUILayout.Label("! " + formError, small);
        }
        Space();
        if (Button("Cancel")) { formError = null; net.Stop(null); Go(Screen2.Online); }
        EndPanel();
    }

    private void DrawHowToPlay()
    {
        BeginPanel();
        GUILayout.Label("How to play", title);
        GUILayout.Label(
            "Patintero is a traditional Filipino game. You are the RUNNER.\n\n" +
            "1. Start at the bottom of the court. Get past every line and run INTO THE HOUSE DOOR at the top.\n" +
            "2. Then run back DOWN to the start. Each trip (door or start) = 1 point. The house walls are solid: only the door lets you in.\n" +
            "   While you stand in the door the taggers must step back, so you can always come out - but be quick!\n" +
            "3. Taggers (red, or yellow in colour-blind mode) guard the lines. They can only move ALONG their line.\n" +
            "   The grass between two lines is safe: stop there, let the tagger move away, then dash across.\n" +
            "   Your GREEN teammate (bot) waits by the next line on the other side to lure the tagger away. (Settings: Bot teammate)\n" +
            "4. If a tagger touches you (inside its ring) you lose a life and go back to the start.\n" +
            "5. Score " + gm.pointsToWin + " points to win. Taggers get faster after every point.\n\n" +
            "2 PLAYERS (same phone): player 1 is the RUNNER, player 2 steers the tagger with the WHITE ring - always the one on the\n" +
            "   runner's next line. Phone: P1 drags on the LEFT half, P2 drags left/right on the RIGHT half. Keyboard: P1 WASD, P2 arrows or J/L.\n" +
            "   The runner wins by scoring " + gm.pointsToWin + " points; the tagger wins by taking all the runner's lives. 2-player games don't change your scores.\n\n" +
            "ONLINE (2 phones on the same Wi-Fi or a phone hotspot): phone 1 taps HOST (runner), phone 2 taps JOIN (tagger) and picks the game\n" +
            "   or types the address shown on the host. Phone 2 drags left/right anywhere to steer its tagger.\n\n" +
            "CONTROLS\nPhone: touch anywhere and drag to move (a joystick appears under your finger). Tap II to pause.\n" +
            "Keyboard: WASD / Arrow keys to move, P or Esc to pause, Space to start.\n\n" +
            "TIP: Wait for a tagger to move away, then dash through the gap!", label);
        if (Button("Back")) Go(Screen2.MainMenu);
        EndPanel();
    }

    private void DrawSettings()
    {
        var s = S;
        BeginPanel();
        GUILayout.Label("Settings", title);

        GUILayout.Label($"Volume: {Mathf.RoundToInt(s.volume * 100)}%", label);
        float v = GUILayout.HorizontalSlider(s.volume, 0f, 1f, GUILayout.Height(ButtonHeight * 0.6f));
        if (!Mathf.Approximately(v, s.volume)) { s.volume = v; AudioListener.volume = v; }

        GUILayout.Label($"Text size: {Mathf.RoundToInt(s.textScale * 100)}%", label);
        GUILayout.BeginHorizontal();
        if (Button("A-")) s.textScale = Mathf.Max(0.8f, s.textScale - 0.1f);
        if (Button("A+")) s.textScale = Mathf.Min(1.6f, s.textScale + 0.1f);
        GUILayout.EndHorizontal();

        GUILayout.Label("Difficulty (game speed and lives):", label);
        GUILayout.BeginHorizontal();
        string[] names = { "Easy", "Normal", "Hard" };
        for (int i = 0; i < 3; i++)
            if (Button((s.difficulty == i ? "> " : "") + names[i])) s.difficulty = i;
        GUILayout.EndHorizontal();
        if (settingsFromPause) GUILayout.Label("(Difficulty applies from the next game.)", small);

        s.haptics = Toggle("Vibration when tagged", s.haptics);
        s.highContrast = Toggle("High-contrast text panels", s.highContrast);
        bool rings = Toggle("Show tagger danger rings", s.dangerRings);
        bool cb = Toggle("Colour-blind friendly taggers (yellow)", s.colorblindTaggers);
        if (rings != s.dangerRings || cb != s.colorblindTaggers)
        {
            s.dangerRings = rings;
            s.colorblindTaggers = cb;
            gm.ApplyVisualSettings();
        }
        s.leftHandedPause = Toggle("Pause button on the left", s.leftHandedPause);
        bool bot = Toggle("Bot teammate (green) lures taggers away", s.botTeammate);
        if (bot != s.botTeammate)
        {
            s.botTeammate = bot;
            gm.ApplyBotSetting();
        }

        Space();
        GUILayout.Label("Player data", label);
        if (Button("Reset my scores"))
            Confirm("Reset all scores for this player?", () => GameServices.Save.ResetActiveProfileStats());

        Space();
        GUILayout.Label("Developer / performance (Week 16)", label);
        GUILayout.BeginHorizontal();
        if (Button((s.targetFps == 30 ? "> " : "") + "30 FPS")) s.targetFps = 30;
        if (Button((s.targetFps == 60 ? "> " : "") + "60 FPS")) s.targetFps = 60;
        GUILayout.EndHorizontal();
        s.showPerfOverlay = Toggle("Show performance overlay", s.showPerfOverlay);
        s.optimizedHud = Toggle("Optimized HUD (cached text)", s.optimizedHud);
        var perf = PerformanceMonitor.Instance;
        if (perf != null)
        {
            if (perf.IsCapturing) GUILayout.Label($"Capturing... {perf.CaptureSecondsLeft:0}s left", small);
            else if (Button("Record 60 s performance capture")) perf.StartCapture(60f);
            if (!string.IsNullOrEmpty(perf.LastCapturePath)) GUILayout.Label("Saved: " + perf.LastCapturePath, small);
        }

        Space();
        if (Button("Save and go back")) CloseSettings();
        EndPanel();
    }

    private void CloseSettings()
    {
        var s = S;
        s.Sanitize();
        GameServices.ApplySettings();
        gm.ApplyVisualSettings();
        GameServices.Save.Save();
        if (settingsFromPause) settingsFromPause = false;
        else Go(settingsReturn);
    }

    private bool Toggle(string text, bool value)
    {
        bool result = GUILayout.Toggle(value, (value ? "[ON]  " : "[OFF]  ") + text, button, GUILayout.Height(ButtonHeight));
        if (result != value) Sfx.Play(Sfx.Sound.Click);
        return result;
    }

    private void DrawLeaderboard()
    {
        BeginPanel();
        GUILayout.Label("Leaderboard", title);
        GUILayout.Label("Players on this device", center);
        Space();
        var list = GameServices.Save.Leaderboard();
        if (list.Count == 0) GUILayout.Label("No players yet.", label);
        for (int i = 0; i < list.Count; i++)
        {
            var p = list[i];
            string time = p.bestWinSeconds > 0 ? $"fastest win {p.bestWinSeconds:0.0}s" : "no win yet";
            string me = p.id == GameServices.Save.Data.activeProfileId ? "  <- you" : "";
            GUILayout.Label($"{i + 1}. {p.displayName} - best {p.bestScore} pts, {time}{me}", label);
        }
        Space();
        var active = GameServices.Save.ActiveProfile;
        if (active != null && active.recentRuns.Count > 0)
        {
            GUILayout.Label("Your recent games:", label);
            foreach (var r in active.recentRuns)
                GUILayout.Label($"  {(r.won ? "WIN " : "LOSS")}  {r.score} pts  {r.seconds:0.0}s  " +
                                new DateTime(r.utcTicks, DateTimeKind.Utc).ToLocalTime().ToString("MMM d, HH:mm"), small);
        }
        if (Button("Back")) Go(Screen2.MainMenu);
        EndPanel();
    }

    private void DrawCredits()
    {
        BeginPanel();
        GUILayout.Label("Credits", title);
        GUILayout.Label(
            "PATINTERO PIXEL ADVENTURE\n" +
            "Theme: Philippine Games and Sports\n\n" +
            "Game design, programming and art: ESPINOCILLA\n" +
            "Course: MOBILE DEV 002 - Advanced Mobile Application Development\n" +
            "University of La Salette, College of Information Technology\n\n" +
            "Engine: Unity " + Application.unityVersion + " (Unity Technologies)\n" +
            "Sound effects: generated in code (no third-party audio files)\n\n" +
            "AI assistance (disclosed): Claude (Anthropic) was used to help write and explain parts of the " +
            "source code and documentation templates. All AI-assisted work was reviewed, tested and modified " +
            "by the developer. See Docs/Week13/Responsible_Development_Record.md.\n\n" +
            "Patintero is a traditional Filipino children's game; this game is an original digital version.", label);
        if (Button("Back")) Go(Screen2.MainMenu);
        EndPanel();
    }

    private void Confirm(string text, Action onYes)
    {
        confirmText = text;
        confirmAction = onYes;
    }

    private void DrawConfirm()
    {
        BeginPanel(0.6f, 0.5f);
        GUILayout.Label(confirmText, center);
        Space();
        GUILayout.BeginHorizontal();
        if (Button("Yes")) { var a = confirmAction; confirmAction = null; a(); }
        if (Button("No")) confirmAction = null;
        GUILayout.EndHorizontal();
        EndPanel();
    }

    // ---------------- In game ----------------

    private void DrawHud(bool showPause)
    {
        using (HudMarker.Auto())
        {
            Rect safe = Safe;
            float pad = unit * 0.6f;
            float bh = ButtonHeight;

            if (S.optimizedHud) RefreshHudCache();
            else BuildHudStrings(); // un-optimised path kept only for before/after measurement

            float x = S.leftHandedPause ? safe.x + pad + bh + pad : safe.x + pad;
            float lineH = unit * 1.5f;
            if (S.highContrast && Event.current.type == EventType.Repaint)
                GUI.DrawTexture(new Rect(x - pad * 0.5f, safe.y + pad * 0.5f, unit * 16f, lineH * 4.2f), solidTex);

            ShadowLabel(new Rect(x, safe.y + pad, unit * 30, lineH), hudScore, hud);
            ShadowLabel(new Rect(x, safe.y + pad + lineH, unit * 30, lineH), hudLives, hud);
            ShadowLabel(new Rect(x, safe.y + pad + lineH * 2, unit * 30, lineH), hudGoal, hud);
            ShadowLabel(new Rect(x, safe.y + pad + lineH * 3, unit * 30, lineH), hudTime, hud);
            if (gm.TwoPlayer) DrawTwoPlayerHud(safe, lineH);

            if (showPause)
            {
                float px = S.leftHandedPause ? safe.x + pad : safe.xMax - pad - bh;
                if (GUI.Button(new Rect(px, safe.y + pad, bh, bh), "II", button)) { Sfx.Play(Sfx.Sound.Click); gm.Pause(); }
            }
        }
    }

    /// <summary>2-player mode: "P2" above player 2's tagger and a hint for which half of the screen is whose.</summary>
    private void DrawTwoPlayerHud(Rect safe, float lineH)
    {
        var cam = Camera.main;
        var t = gm.P2Tagger;
        if (cam != null && t != null)
        {
            Vector3 sp = cam.WorldToScreenPoint(t.transform.position + Vector3.up * 0.95f);
            var r = new Rect(sp.x - unit * 2f, Screen.height - sp.y - lineH * 0.5f, unit * 4f, lineH);
            ShadowLabel(r, "P2", center);
        }
        if (gm.RunSeconds < 6f)
        {
            var hint = new Rect(safe.x, safe.yMax - lineH * 1.6f, safe.width, lineH);
            string hintText = gm.IsOnlineClient ? "YOU are P2 TAGGER (white ring): drag left/right anywhere"
                            : gm.IsOnlineHost ? "YOU are the RUNNER - player 2 steers the white-ring tagger on the other phone"
                            : "P1 RUNNER: left half / WASD          P2 TAGGER: right half / arrows";
            ShadowLabel(hint, hintText, center);
        }
    }

    private void RefreshHudCache()
    {
        int seconds = Mathf.FloorToInt(gm.RunSeconds);
        if (gm.Score == cachedScore && gm.Lives == cachedLives && gm.PointsToWin == cachedPointsToWin &&
            gm.HeadingUp == cachedHeading && seconds == cachedSeconds && hudScore != null) return;

        cachedScore = gm.Score; cachedLives = gm.Lives; cachedPointsToWin = gm.PointsToWin;
        cachedHeading = gm.HeadingUp; cachedSeconds = seconds;
        BuildHudStrings();
    }

    private void BuildHudStrings()
    {
        hudScore = $"Score: {gm.Score}/{gm.PointsToWin}";
        hudLives = $"Lives: {gm.Lives}";
        hudGoal = gm.HeadingUp ? "Goal: run into the house DOOR  ^" : "Goal: run back to the BOTTOM  v";
        hudTime = $"Time: {Mathf.FloorToInt(gm.RunSeconds)}s";
    }

    private void DrawFlash()
    {
        string msg = gm.FlashMessage;
        if (msg == null) return;
        Rect safe = Safe;
        var r = new Rect(safe.x, safe.y + safe.height * 0.35f, safe.width, unit * 2.5f);
        if (Event.current.type == EventType.Repaint) GUI.DrawTexture(r, S.highContrast ? solidTex : panelTex);
        ShadowLabel(r, msg, center);
    }

    private void DrawReady()
    {
        BeginPanel(0.7f, 0.6f);
        GUILayout.Label("Ready?", title);
        if (gm.IsOnlineClient)
        {
            GUILayout.Label("CONNECTED! You are P2, the TAGGER.\nYou steer the tagger with the WHITE ring - always the one on the runner's next line.\n" +
                            "Drag left/right anywhere on the screen (keyboard: arrows or J/L).\n\nWaiting for the runner to press START...", center);
            Space();
            if (Button("Leave game")) { gm.QuitToMenu(); Go(Screen2.MainMenu); }
            EndPanel();
            return;
        }
        if (gm.IsOnlineHost)
            GUILayout.Label("ONLINE MATCH - player 2 is connected on the other phone.\nYou are the RUNNER: get into the house DOOR and back " + gm.PointsToWin + " times.\n\n" +
                            "Drag anywhere to move  |  Keyboard: WASD / Arrows", center);
        else if (gm.TwoPlayer)
            GUILayout.Label("2 PLAYERS\nP1 RUNNER: get into the house DOOR and back " + gm.PointsToWin + " times.\n" +
                            "P2 TAGGER: you steer the tagger with the WHITE ring (the one on the runner's next line).\n\n" +
                            "Phone: P1 drags on the LEFT half, P2 drags left/right on the RIGHT half\nKeyboard: P1 WASD  |  P2 arrows or J/L", center);
        else
        GUILayout.Label("Get past the taggers into the house DOOR, then back DOWN.\nEach trip = 1 point. Don't let a tagger's ring touch you!\n\n" +
                        "Drag your finger to move  |  Keyboard: WASD / Arrows", center);
        Space();
        if (Button("START  (tap or Space)")) gm.BeginPlaying();
        if (Button(gm.IsOnlineHost ? "End online match" : "Back to menu")) { gm.QuitToMenu(); Go(Screen2.MainMenu); }
        EndPanel();
    }

    private void DrawPause()
    {
        BeginPanel(0.6f, 0.7f);
        GUILayout.Label("Paused", title);
        if (gm.IsOnlineClient)
        {
            GUILayout.Label("The game is paused.", center);
            if (Button("Resume")) gm.Resume();
            if (Button("Leave game")) Confirm("Leave this online game?", () => { gm.QuitToMenu(); Go(Screen2.MainMenu); });
            EndPanel();
            return;
        }
        if (gm.IsOnlineHost) GUILayout.Label("Online match: player 2 sees this pause too.", center);
        if (Button("Resume")) gm.Resume();
        if (Button("Restart")) gm.StartRun();
        if (Button("Settings")) { settingsFromPause = true; scroll = Vector2.zero; }
        if (Button("How to play")) { gm.QuitToMenu(); Go(Screen2.HowToPlay); }
        if (Button("Quit to menu")) Confirm("Quit this game? This run will not be saved.", () => { gm.QuitToMenu(); Go(Screen2.MainMenu); });
        EndPanel();
    }

    private void DrawResults()
    {
        bool won = gm.state == GameManager.State.Won;
        var p = GameServices.Save.ActiveProfile;
        BeginPanel(0.6f, 0.75f);
        if (gm.IsOnlineClient)
        {
            GUILayout.Label(won ? "THE RUNNER WINS" : "YOU WIN, TAGGER!", title);
            GUILayout.Label($"Runner score: {gm.Score}/{gm.PointsToWin}   Time: {gm.RunSeconds:0.0}s", center);
            GUILayout.Label("Waiting for the runner to play again...", center);
            Space();
            if (Button("Leave game")) { gm.QuitToMenu(); Go(Screen2.MainMenu); }
            EndPanel();
            return;
        }
        if (gm.IsOnlineHost)
        {
            GUILayout.Label(won ? "YOU WIN, RUNNER!" : "THE TAGGER WINS", title);
            GUILayout.Label($"Score: {gm.Score}/{gm.PointsToWin}   Time: {gm.RunSeconds:0.0}s", center);
            GUILayout.Label("Online match - not recorded on your profile.", center);
        }
        else if (gm.TwoPlayer)
        {
            GUILayout.Label(won ? "P1 RUNNER WINS!" : "P2 TAGGER WINS!", title);
            GUILayout.Label($"Runner score: {gm.Score}/{gm.PointsToWin}   Time: {gm.RunSeconds:0.0}s", center);
            GUILayout.Label("Swap the phone and play again!", center);
        }
        else
        {
            GUILayout.Label(won ? "YOU WIN!" : "GAME OVER", title);
            GUILayout.Label($"Score: {gm.Score}/{gm.PointsToWin}   Time: {gm.RunSeconds:0.0}s", center);
            if (gm.LastRunWasNewBest) GUILayout.Label("NEW PERSONAL BEST!", center);
            if (p != null) GUILayout.Label($"{p.displayName}'s best: {p.bestScore} pts", center);
        }
        if (!string.IsNullOrEmpty(GameServices.Save.LastError)) GUILayout.Label("! " + GameServices.Save.LastError, small);
        Space();
        if (Button("Play again (R)")) gm.StartRun();
        if (Button(gm.IsOnlineHost ? "End online match" : "Main menu")) { gm.QuitToMenu(); Go(Screen2.MainMenu); }
        EndPanel();
    }

    private static void ShadowLabel(Rect r, string text, GUIStyle style)
    {
        var old = style.normal.textColor;
        style.normal.textColor = new Color(0, 0, 0, 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
        style.normal.textColor = Color.white;
        GUI.Label(r, text, style);
        style.normal.textColor = old;
    }

    private static Texture2D MakeTex(Color c)
    {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }
}

internal static class ListCopyExtensions
{
    // Copy so a profile can be deleted while the list is being drawn.
    public static T[] ToArrayCopy<T>(this System.Collections.Generic.IReadOnlyList<T> list)
    {
        var a = new T[list.Count];
        for (int i = 0; i < a.Length; i++) a[i] = list[i];
        return a;
    }
}
