using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Patintero rules (see PatinteroRun for the pure rule logic):
///  - Run from the bottom of the court past every line to the top, then back down again.
///  - Each successful crossing scores 1 point. Reach the target score to win.
///  - Taggers guard each line and can only move along it. If one touches you, you lose a life
///    and go back to the start. Lose all lives and it's game over.
///  - Taggers get faster with every point.
///
/// Created automatically when the scene loads if it isn't already in the scene.
/// Also creates the UI, the touch joystick and the performance monitor.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum State { Menu, Ready, Playing, Paused, Won, Lost }

    [Header("Rules")]
    public int startingLives = 3;
    public int pointsToWin = 6;
    [Tooltip("Centre-to-centre distance at which a tagger catches the runner (about where the two bodies touch).")]
    public float tagDistance = 0.75f;
    public float invulnerableTime = 1.5f;
    [Tooltip("How far past the outer line the runner must go to score.")]
    public float goalMargin = 0.6f;

    [Header("Taggers")]
    public float taggerBaseSpeed = 2.4f;
    public float taggerSpeedPerPoint = 0.25f;
    public Color taggerColor = new Color(1f, 0.35f, 0.35f);
    public Color colorblindTaggerColor = new Color(1f, 0.85f, 0f);
    public Color botColor = new Color(0.2f, 0.85f, 0.35f);

    [Header("Scene object names")]
    public string[] horizontalLineNames = { "HorizontalLine1", "HorizontalLine2", "HorizontalLine3" };
    public string centerLineName = "CenterLine";
    public string groundName = "Ground";
    public string houseName = "HouseBody";
    public string doorName = "HouseDoor";

    [Header("House")]
    [Tooltip("Radius of the runner's feet when walking past the house walls and through the door.")]
    public float feetRadius = 0.3f;
    [Tooltip("How far the feet must step into the doorway to score.")]
    public float doorEnterDepth = 0.35f;

    public static GameManager Instance { get; private set; }
    public static bool IsPlaying => Instance != null && Instance.state == State.Playing;
    /// <summary>True when this device runs the game rules (false on the online tagger's phone, which only displays).</summary>
    public static bool IsSimulating => IsPlaying && !Instance.IsOnlineClient;

    public State state { get; private set; } = State.Menu;
    public PatinteroRun Run { get; private set; }
    public int Score => IsOnlineClient ? remote.score : Run?.Score ?? 0;
    public int Lives => IsOnlineClient ? remote.lives : Run?.Lives ?? 0;
    public int PointsToWin => IsOnlineClient ? remote.pointsToWin : Run?.PointsToWin ?? pointsToWin;
    public bool HeadingUp => IsOnlineClient ? remote.headingUp : Run?.HeadingUp ?? true;

    /// <summary>2-player mode (same phone or online): player 1 is the runner, player 2 steers one tagger.</summary>
    public bool TwoPlayer { get; private set; }
    /// <summary>Online match, this phone is the host (player 1, runner).</summary>
    public bool IsOnlineHost { get; private set; }
    /// <summary>Online match, this phone is player 2 (tagger) and only shows what the host sends.</summary>
    public bool IsOnlineClient { get; private set; }
    /// <summary>2 players sharing this one device (split screen / keyboard).</summary>
    public bool LocalTwoPlayer => TwoPlayer && !IsOnlineHost && !IsOnlineClient;
    /// <summary>Message for the main menu after an online match ended (e.g. connection lost).</summary>
    public string OnlineNotice { get; set; }
    /// <summary>The tagger player 2 controls right now (null in 1-player mode).</summary>
    public Tagger P2Tagger { get; private set; }
    public float RunSeconds { get; private set; }
    public bool LastRunWasNewBest { get; private set; }
    public string FlashMessage => IsOnlineClient
        ? (string.IsNullOrEmpty(remote.flash) ? null : remote.flash)
        : (Time.time < flashUntil ? flashMessage : null);

    private NetSession.Snapshot remote = new NetSession.Snapshot();
    private readonly NetSession.Snapshot outgoing = new NetSession.Snapshot();
    private NetSession Net => NetSession.Instance;

    private PlayerController player;
    private Vector2 playerStart;
    private readonly List<Tagger> taggers = new List<Tagger>();
    private BotTeammate bot;
    private float topLineY;
    private float bottomLineY;
    private float topGoalY;    // runner (sprite centre) must get above this to score going UP
    private float bottomGoalY; // ... and below this to score going DOWN
    private bool hasDoor;
    private float houseFrontY;      // bottom edge of the house wall
    private Rect doorClearZone;     // taggers keep out of this while the runner uses the door
    private float doorClearUntil;

    [Header("Doorway")]
    [Tooltip("Seconds the doorway stays clear after the runner steps out of the door.")]
    public float doorGraceTime = 0.7f;
    private float invulnerableUntil;
    private string flashMessage;
    private float flashUntil;
    private float speedMultiplier = 1f;

    // Camera fitting: phones range from 4:3 tablets to 21:9 phones; the whole court must be visible.
    private Bounds courtBounds;
    private bool hasCourtBounds;
    private float designOrthoSize;
    private int lastScreenW, lastScreenH;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (FindAnyObjectByType<GameManager>() == null)
            new GameObject("GameManager").AddComponent<GameManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Input.backButtonLeavesApp = false; // Android back button pauses / goes back instead

        if (GetComponent<GameUI>() == null) gameObject.AddComponent<GameUI>();
        if (GetComponent<TouchJoystick>() == null) gameObject.AddComponent<TouchJoystick>();
        if (GetComponent<PerformanceMonitor>() == null) gameObject.AddComponent<PerformanceMonitor>();
        if (GetComponent<TwoPlayerInput>() == null) gameObject.AddComponent<TwoPlayerInput>();
        if (GetComponent<NetSession>() == null) gameObject.AddComponent<NetSession>();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        player = FindAnyObjectByType<PlayerController>();
        if (player == null)
        {
            Debug.LogError("GameManager: no PlayerController found in the scene.");
            enabled = false;
            return;
        }

        // Graphics: paint the scenery (keeps every object's bounds) and animate the runner.
        EnvironmentArt.Apply();
        if (!player.TryGetComponent(out CharacterAnimator _)) player.gameObject.AddComponent<CharacterAnimator>();

        _ = GameServices.Save; // load profile + settings early
        playerStart = player.transform.position;
        SetupCourt();
        ApplyVisualSettings();
        QuitToMenu();
    }

    private void SetupCourt()
    {
        // Lines that the taggers guard.
        var lines = new List<Bounds>();
        foreach (var lineName in horizontalLineNames)
        {
            if (TryGetBounds(lineName, out Bounds b)) lines.Add(b);
            else Debug.LogWarning($"GameManager: line '{lineName}' not found.");
        }

        if (lines.Count == 0)
        {
            // Fallback court if the scene objects were renamed.
            lines.Add(new Bounds(new Vector3(0, -2), new Vector3(12, 0.1f)));
            lines.Add(new Bounds(new Vector3(0, 0), new Vector3(12, 0.1f)));
            lines.Add(new Bounds(new Vector3(0, 2), new Vector3(12, 0.1f)));
        }

        topLineY = float.MinValue;
        bottomLineY = float.MaxValue;
        foreach (var line in lines)
        {
            topLineY = Mathf.Max(topLineY, line.center.y);
            bottomLineY = Mathf.Min(bottomLineY, line.center.y);
            SpawnTagger(Tagger.LineAxis.Horizontal, line.center, line.min.x, line.max.x);
        }

        bool hasCenter = TryGetBounds(centerLineName, out Bounds center);
        if (hasCenter)
            SpawnTagger(Tagger.LineAxis.Vertical, center.center, bottomLineY, topLineY);

        // Keep the runner inside the playing field.
        if (TryGetBounds(groundName, out Bounds ground))
        {
            courtBounds = ground;
            hasCourtBounds = true;
            const float inset = 0.5f;
            player.bounds = Rect.MinMaxRect(ground.min.x + inset, ground.min.y + inset,
                                            ground.max.x - inset, ground.max.y - inset);
            player.useBounds = true;
        }

        // Goals: by default just past the outer lines.
        topGoalY = topLineY + goalMargin;
        bottomGoalY = bottomLineY - goalMargin;

        // The house at the top is the goal: its walls are solid, so the only way "up" is through the door.
        hasDoor = SetupHouse();

        // Bot teammate that lures taggers away from the player.
        var lineYs = lines.ConvertAll(l => l.center.y);
        lineYs.Sort();
        SpawnBot(lineYs.ToArray(), hasCenter ? center.center.x : 0f);
    }

    private void SpawnBot(float[] lineYs, float centerX)
    {
        var go = new GameObject("Bot Teammate");
        go.transform.position = new Vector3(playerStart.x + 1.6f, playerStart.y, player.transform.position.z + 0.05f);
        go.transform.localScale = player.transform.lossyScale;

        var sr = go.AddComponent<SpriteRenderer>();
        if (player.SpriteRenderer != null)
        {
            sr.sprite = player.SpriteRenderer.sprite;
            sr.sharedMaterial = player.SpriteRenderer.sharedMaterial;
            sr.sortingLayerID = player.SpriteRenderer.sortingLayerID;
            sr.sortingOrder = player.SpriteRenderer.sortingOrder - 2; // shirt layer goes at -1
        }

        var anim = go.AddComponent<CharacterAnimator>();
        if (player.TryGetComponent(out CharacterAnimator playerAnim)) anim.pixelsPerUnit = playerAnim.pixelsPerUnit;
        anim.EnableShirtLayer();
        if (anim.HasShirtLayer) anim.SetShirtColor(botColor);
        else sr.color = botColor;

        bot = go.AddComponent<BotTeammate>();
        bot.player = player.transform;
        bot.lineYs = lineYs;
        bot.centerX = centerX;
        bot.area = player.useBounds ? player.bounds : Rect.MinMaxRect(-7f, -4.5f, 7f, 4.5f);
        bot.SetHome(go.transform.position);
        ApplyBotSetting();
    }

    /// <summary>Shows / hides the bot teammate and tells the taggers about it (Settings > Bot teammate).</summary>
    public void ApplyBotSetting()
    {
        if (bot == null) return;
        bool on = GameServices.Settings.botTeammate;
        bot.gameObject.SetActive(on);
        foreach (var t in taggers) t.decoy = on ? bot.transform : null;
    }

    /// <summary>
    /// Makes the house walls solid around the door and moves the UP goal into the doorway,
    /// so a point going up is only scored by walking into the door.
    /// </summary>
    private bool SetupHouse()
    {
        if (!TryGetBounds(houseName, out Bounds house) || !TryGetBounds(doorName, out Bounds door))
        {
            Debug.LogWarning($"GameManager: '{houseName}' or '{doorName}' not found; scoring uses the top line instead.");
            return false;
        }

        float r = feetRadius;
        float far = 100f; // walls reach past the court edges so the runner can't walk around the house
        float front = house.min.y - r;
        player.solids = new[]
        {
            Rect.MinMaxRect(-far, front, door.min.x + r, far),            // wall left of the door (and the yard beside it)
            Rect.MinMaxRect(door.max.x - r, front, far, far),             // wall right of the door
            Rect.MinMaxRect(-far, door.min.y + 0.9f, far, far),            // inside the house, behind the doorway
        };

        // Area in front of the door that taggers must leave while the runner is in the doorway:
        // door width + tag reach + a step on each side, from the house front down past the top line.
        houseFrontY = house.min.y;
        float halfWidth = door.extents.x + tagDistance + 0.5f;
        doorClearZone = Rect.MinMaxRect(door.center.x - halfWidth, Mathf.Min(house.min.y - 1.6f, topLineY - 1.2f),
                                        door.center.x + halfWidth, house.min.y + 0.1f);

        player.doorAssist = true;
        player.doorX = door.center.x;
        player.doorEntranceY = house.min.y;

        // Score when the feet are doorEnterDepth inside the doorway.
        topGoalY = door.min.y + doorEnterDepth - player.footOffset;
        if (topGoalY <= topLineY) Debug.LogWarning("GameManager: the top guard line is inside the house door.");
        return true;
    }

    private void SpawnTagger(Tagger.LineAxis axis, Vector3 position, float min, float max)
    {
        var go = new GameObject($"Tagger ({axis}) {taggers.Count + 1}");
        go.transform.position = new Vector3(position.x, position.y, player.transform.position.z + 0.1f);
        go.transform.localScale = player.transform.lossyScale;

        var sr = go.AddComponent<SpriteRenderer>();
        if (player.SpriteRenderer != null)
        {
            sr.sprite = player.SpriteRenderer.sprite;
            sr.sharedMaterial = player.SpriteRenderer.sharedMaterial;
            sr.sortingLayerID = player.SpriteRenderer.sortingLayerID;
            sr.sortingOrder = player.SpriteRenderer.sortingOrder - 2; // its shirt layer goes at -1
        }
        sr.color = taggerColor;

        // Same walk animation as the runner, with a separately tinted shirt (see Tagger.ApplyVisuals).
        var anim = go.AddComponent<CharacterAnimator>();
        if (player.TryGetComponent(out CharacterAnimator playerAnim)) anim.pixelsPerUnit = playerAnim.pixelsPerUnit;
        anim.EnableShirtLayer();

        var tagger = go.AddComponent<Tagger>();
        tagger.axis = axis;
        tagger.min = min;
        tagger.max = max;
        tagger.target = player.transform;
        taggers.Add(tagger);
    }

    private static bool TryGetBounds(string objectName, out Bounds bounds)
    {
        var go = GameObject.Find(objectName);
        if (go != null && go.TryGetComponent(out Renderer r))
        {
            bounds = r.bounds;
            return true;
        }
        bounds = default;
        return false;
    }

    /// <summary>Re-applies tagger colour / danger rings after settings change.</summary>
    public void ApplyVisualSettings()
    {
        var s = GameServices.Settings;
        Color c = s.colorblindTaggers ? colorblindTaggerColor : taggerColor;
        foreach (var t in taggers) t.ApplyVisuals(c, s.dangerRings, tagDistance);
    }

    // ---------------- Flow (called by GameUI) ----------------

    public void QuitToMenu()
    {
        EndOnline();
        Run = null;
        SetPlayer2Tagger(null);
        player.Teleport(playerStart);
        foreach (var t in taggers) t.ResetToHome();
        if (bot != null) bot.ResetToHome();
        SetState(State.Menu);
    }

    /// <summary>Starts a new run in 1-player or local 2-player mode.</summary>
    public void StartRun(bool twoPlayer)
    {
        TwoPlayer = twoPlayer;
        StartRun();
    }

    /// <summary>Starts a new run in the current mode (shows the "ready" screen first).</summary>
    public void StartRun()
    {
        SetPlayer2Tagger(null);
        var difficulty = (Difficulty)GameServices.Settings.difficulty;
        int lives = startingLives;
        switch (difficulty)
        {
            case Difficulty.Easy: speedMultiplier = 0.75f; lives = startingLives + 2; break;
            case Difficulty.Hard: speedMultiplier = 1.2f; break;
            default: speedMultiplier = 1f; break;
        }

        // Goals already include the margin (and the door for the UP goal), so margin 0 here.
        Run = new PatinteroRun(lives, pointsToWin, bottomGoalY, topGoalY, 0f);
        RunSeconds = 0f;
        LastRunWasNewBest = false;
        invulnerableUntil = 0f;
        doorClearUntil = 0f;
        flashMessage = null;
        player.Teleport(playerStart);
        foreach (var t in taggers)
        {
            t.speed = taggerBaseSpeed * speedMultiplier;
            t.ResetToHome();
        }
        if (bot != null) bot.ResetToHome();
        ApplyVisualSettings();
        SetState(State.Ready);
    }

    public void BeginPlaying()
    {
        if (state == State.Ready) SetState(State.Playing);
    }

    public void Pause()
    {
        if (IsOnlineClient) { if (state == State.Playing) Net?.RequestPause(); return; } // the host decides
        if (state == State.Playing) SetState(State.Paused);
    }

    public void Resume()
    {
        if (IsOnlineClient) { if (state == State.Paused) Net?.RequestResume(); return; }
        if (state == State.Paused) SetState(State.Playing);
    }

    // ---------------- Online 2-player (two phones) ----------------

    /// <summary>Starts / ends online matches when the network session connects or drops.</summary>
    private void PollOnline()
    {
        var net = Net;
        if (net == null) return;

        if (IsOnlineHost || IsOnlineClient)
        {
            if (!net.Connected)
            {
                string reason = net.EndReason ?? "The online game ended.";
                QuitToMenu();
                OnlineNotice = reason;
                return;
            }
        }
        else if (state == State.Menu && net.Connected)
        {
            if (net.CurrentRole == NetSession.Role.Host) StartOnlineHostMatch();
            else if (net.CurrentRole == NetSession.Role.Client) EnterOnlineClient();
        }

        if (IsOnlineHost)
        {
            if (net.PauseRequested) { net.PauseRequested = false; Pause(); }
            if (net.ResumeRequested) { net.ResumeRequested = false; Resume(); }
        }
    }

    /// <summary>This phone hosts: player 1 runs here, player 2's tagger input comes over the network.</summary>
    private void StartOnlineHostMatch()
    {
        IsOnlineHost = true;
        IsOnlineClient = false;
        OnlineNotice = null;
        TwoPlayer = true;
        StartRun();
    }

    /// <summary>This phone is player 2: it shows the host's game and sends tagger input.</summary>
    private void EnterOnlineClient()
    {
        IsOnlineClient = true;
        IsOnlineHost = false;
        TwoPlayer = true;
        OnlineNotice = null;
        Run = null;
        SetPlayer2Tagger(null);
        player.SetRemoteDriven(true);
        remote = new NetSession.Snapshot
        {
            state = (byte)State.Ready, pointsToWin = pointsToWin, lives = startingLives,
            headingUp = true, player = playerStart, botActive = bot != null && bot.gameObject.activeSelf
        };
        SetState(State.Ready);
    }

    /// <summary>Leaves any online match (also closes the connection).</summary>
    private void EndOnline()
    {
        if (!IsOnlineHost && !IsOnlineClient) return;
        if (IsOnlineClient) player.SetRemoteDriven(false);
        if (Net != null && Net.CurrentRole != NetSession.Role.None) Net.Stop(null);
        IsOnlineHost = IsOnlineClient = false;
        TwoPlayer = false;
        remote = new NetSession.Snapshot();
        ApplyBotSetting();
    }

    /// <summary>Host: sends what the other phone needs to draw the game.</summary>
    private void SendOnlineState()
    {
        var s = outgoing;
        s.state = (byte)state;
        s.score = Score;
        s.lives = Lives;
        s.pointsToWin = PointsToWin;
        s.headingUp = HeadingUp;
        s.runSeconds = RunSeconds;
        s.playerVisible = player.SpriteRenderer == null || player.SpriteRenderer.enabled;
        s.player = player.transform.position;
        s.botActive = bot != null && bot.gameObject.activeSelf;
        s.bot = bot != null ? (Vector2)bot.transform.position : Vector2.zero;
        if (s.taggers.Length != taggers.Count) s.taggers = new Vector2[taggers.Count];
        for (int i = 0; i < taggers.Count; i++) s.taggers[i] = taggers[i].transform.position;
        s.p2Index = P2Tagger != null ? taggers.IndexOf(P2Tagger) : -1;
        s.flash = FlashMessage ?? "";
        Net.SendStateIfDue(s);
    }

    /// <summary>Player 2's phone: show the latest state from the host (smoothed) and send our input.</summary>
    private void UpdateOnlineClient()
    {
        var net = Net;
        if (net.Latest != null) remote = net.Latest;

        var hostState = (State)remote.state;
        if (hostState != state) SetState(hostState);
        RunSeconds = remote.runSeconds;

        float k = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
        Follow(player.transform, remote.player, k);
        for (int i = 0; i < taggers.Count && i < remote.taggers.Length; i++) Follow(taggers[i].transform, remote.taggers[i], k);
        if (bot != null)
        {
            if (bot.gameObject.activeSelf != remote.botActive) bot.gameObject.SetActive(remote.botActive);
            if (remote.botActive) Follow(bot.transform, remote.bot, k);
        }
        SetPlayer2Tagger(remote.p2Index >= 0 && remote.p2Index < taggers.Count ? taggers[remote.p2Index] : null);

        net.LocalInput = state == State.Playing && TwoPlayerInput.Instance != null ? TwoPlayerInput.Instance.Value : 0f;

        // Keys: Esc / Back and P ask the host to pause / resume; on other screens Esc leaves.
        bool back = Input.GetKeyDown(KeyCode.Escape);
        if (state == State.Playing && (back || Input.GetKeyDown(KeyCode.P))) Pause();
        else if (state == State.Paused && (back || Input.GetKeyDown(KeyCode.P))) Resume();
        else if (back && state != State.Paused) QuitToMenu();
    }

    private static void Follow(Transform t, Vector2 target, float k)
    {
        Vector3 p = t.position;
        Vector2 next = ((Vector2)p - target).sqrMagnitude > 1.5f * 1.5f ? target : Vector2.Lerp(p, target, k); // snap on teleports
        t.position = new Vector3(next.x, next.y, p.z);
    }

    // ---------------- Loop ----------------

    private void Update()
    {
        PollOnline();
        if (IsOnlineClient)
        {
            UpdateOnlineClient();
            UpdateBlink();
            if (Screen.width != lastScreenW || Screen.height != lastScreenH) FitCamera();
            return;
        }

        bool back = Input.GetKeyDown(KeyCode.Escape); // Esc on desktop, Back button on Android

        switch (state)
        {
            case State.Ready:
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) BeginPlaying();
                else if (back) QuitToMenu();
                break;

            case State.Playing:
                if (back || Input.GetKeyDown(KeyCode.P)) { Pause(); break; }
                RunSeconds += Time.deltaTime;
                UpdatePlaying();
                break;

            case State.Paused:
                if (back || Input.GetKeyDown(KeyCode.P)) Resume();
                break;

            case State.Won:
            case State.Lost:
                if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space)) StartRun();
                else if (back) QuitToMenu();
                break;
        }

        UpdateBlink();
        if (IsOnlineHost) SendOnlineState();

        if (Screen.width != lastScreenW || Screen.height != lastScreenH) FitCamera();
    }

    /// <summary>
    /// Zooms the orthographic camera out (never in) so the whole court fits the current aspect ratio,
    /// leaving room at the top for the HUD. The scene's own camera size is the minimum.
    /// </summary>
    private void FitCamera()
    {
        lastScreenW = Screen.width;
        lastScreenH = Screen.height;
        var cam = Camera.main;
        if (cam == null || !cam.orthographic || !hasCourtBounds || Screen.height == 0) return;

        if (designOrthoSize <= 0f) designOrthoSize = cam.orthographicSize;
        const float margin = 0.6f;
        float aspect = (float)Screen.width / Screen.height;
        float needed = Mathf.Max(courtBounds.extents.y, courtBounds.extents.x / aspect) + margin;
        cam.orthographicSize = Mathf.Max(designOrthoSize, needed);
    }

    private void UpdatePlaying()
    {
        Vector2 p = player.transform.position;

        var outcome = Run.UpdateRunner(p.y);
        if (outcome == PatinteroRun.Outcome.Point)
        {
            foreach (var t in taggers) t.speed = (taggerBaseSpeed + taggerSpeedPerPoint * Run.Score) * speedMultiplier;
            Sfx.Play(Sfx.Sound.Point);
            if (Run.HeadingUp) Flash(hasDoor ? "Point! Now run back UP to the door!" : "Point! Now run back UP!");
            else Flash(hasDoor ? "You entered the house! Point! Now run back DOWN!" : "Point! Now run back DOWN!");
        }
        else if (outcome == PatinteroRun.Outcome.Won)
        {
            EndRun(true);
            return;
        }

        UpdateDoorway();
        if (TwoPlayer) UpdatePlayer2();

        if (Time.time < invulnerableUntil) return;

        foreach (var t in taggers)
        {
            if (Vector2.Distance(p, t.transform.position) < tagDistance)
            {
                GetTagged();
                break;
            }
        }
    }

    /// <summary>
    /// Doorway rule: while the runner's feet are in the door (and briefly after stepping out) the taggers
    /// must stay out of the area in front of it, so the runner can always come back out of the house.
    /// </summary>
    private void UpdateDoorway()
    {
        if (!hasDoor) return;
        bool inDoorway = player.FeetPosition.y >= houseFrontY - 0.05f; // only reachable through the door gap
        if (inDoorway) doorClearUntil = Time.time + doorGraceTime;
        bool clear = Time.time < doorClearUntil;
        foreach (var t in taggers)
        {
            t.keepClear = clear;
            t.clearZone = doorClearZone;
        }
    }

    private void GetTagged()
    {
        doorClearUntil = 0f;
        Haptics.Buzz();
        if (Run.Tag() == PatinteroRun.Outcome.Lost)
        {
            EndRun(false);
            return;
        }

        // Back to the start; you have to run the whole way up again.
        Sfx.Play(Sfx.Sound.Tagged);
        player.Teleport(playerStart);
        foreach (var t in taggers) t.ResetToHome();
        if (bot != null) bot.ResetToHome();
        invulnerableUntil = Time.time + invulnerableTime;
        Flash("TAGGED! Back to the start.");
    }

    /// <summary>
    /// 2-player mode: player 2 steers the tagger guarding the line the runner has to cross next
    /// (switching automatically as the runner advances); the other taggers stay on AI.
    /// </summary>
    private void UpdatePlayer2()
    {
        float y = player.transform.position.y;
        bool up = Run.HeadingUp;
        Tagger best = null;
        float bestLine = 0f;
        foreach (var t in taggers)
        {
            if (t.axis != Tagger.LineAxis.Horizontal) continue;
            float lineY = t.HomeY;
            bool ahead = up ? lineY > y : lineY < y;
            if (!ahead) continue;
            if (best == null || (up ? lineY < bestLine : lineY > bestLine)) { best = t; bestLine = lineY; }
        }
        if (best == null) best = P2Tagger; // past every line: keep the last one
        if (best == null) // e.g. right at the start: the nearest line
            foreach (var t in taggers)
                if (t.axis == Tagger.LineAxis.Horizontal &&
                    (best == null || Mathf.Abs(t.HomeY - y) < Mathf.Abs(best.HomeY - y))) best = t;

        SetPlayer2Tagger(best);
        float p2 = IsOnlineHost ? (Net != null ? Net.RemoteInput : 0f) : (TwoPlayerInput.Instance != null ? TwoPlayerInput.Instance.Value : 0f);
        if (P2Tagger != null) P2Tagger.humanInput = p2;
    }

    private void SetPlayer2Tagger(Tagger t)
    {
        if (P2Tagger == t) return;
        if (P2Tagger != null) P2Tagger.SetHumanControlled(false);
        P2Tagger = t;
        if (P2Tagger != null) P2Tagger.SetHumanControlled(true);
    }

    private void EndRun(bool won)
    {
        SetPlayer2Tagger(null);
        if (TwoPlayer)
        {
            // A 2-player match is not a solo run: don't put it on the profile / leaderboard.
            Sfx.Play(Sfx.Sound.Win);
            LastRunWasNewBest = false;
            SetState(won ? State.Won : State.Lost);
            return;
        }
        Sfx.Play(won ? Sfx.Sound.Win : Sfx.Sound.Lose);
        LastRunWasNewBest = GameServices.Save.RecordRun(Run.Score, won, RunSeconds);
        SetState(won ? State.Won : State.Lost);
    }

    private void SetState(State newState)
    {
        state = newState;
        player.canMove = newState == State.Playing && !IsOnlineClient; // the online tagger phone only displays the runner
        Time.timeScale = newState == State.Paused && !IsOnlineClient ? 0f : 1f; // the client keeps drawing while the host is paused
        if (newState == State.Playing) invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + 0.5f);
    }

    // Week 15: interruption handling. Going to the home screen, a phone call or a notification
    // pauses the run and saves, so nothing is lost if Android kills the app in the background.
    private void OnApplicationPause(bool paused)
    {
        if (!paused) return;
        Pause();
        GameServices.Save.Save();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) Pause();
    }

    private void OnApplicationQuit() => GameServices.Save.Save();

    private void Flash(string message)
    {
        flashMessage = message;
        flashUntil = Time.time + 1.5f;
    }

    private void UpdateBlink()
    {
        var sr = player.SpriteRenderer;
        if (sr == null) return;
        if (IsOnlineClient) { sr.enabled = remote.playerVisible; return; } // the host decides the blink
        bool blinking = state == State.Playing && Time.time < invulnerableUntil;
        sr.enabled = !blinking || Mathf.Repeat(Time.time * 10f, 1f) > 0.5f;
    }
}
