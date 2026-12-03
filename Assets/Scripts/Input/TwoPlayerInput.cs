using UnityEngine;

/// <summary>
/// Player 2 (tagger) controls, for 2 players on one phone or on player 2's own phone (online):
///  - Phone: drag left/right on the RIGHT half of the screen (shared phone) or anywhere (own phone).
///  - Keyboard: Left/Right arrows or J/L (the runner uses WASD).
///  - Mouse (editor): press on the right half and drag.
/// Value is -1..1 along the controlled tagger's line.
/// </summary>
public class TwoPlayerInput : MonoBehaviour
{
    public static TwoPlayerInput Instance { get; private set; }

    public float Value { get; private set; }
    public bool TouchActive => fingerId != -1;

    private int fingerId = -1;     // -1 none, -2 mouse
    private Vector2 origin, current;
    private Texture2D knobTex, barTex;

    private float Radius => Mathf.Max(60f, Mathf.Min(Screen.width, Screen.height) * 0.12f);

    private void Awake()
    {
        Instance = this;
        knobTex = TouchJoystick.MakeCircle(64, false);
        barTex = Texture2D.whiteTexture;
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    private void Update()
    {
        var gm = GameManager.Instance;
        // Active for player 2 on a shared phone, or on player 2's own phone in an online match.
        if (gm == null || !(gm.LocalTwoPlayer || gm.IsOnlineClient) || !GameManager.IsPlaying) { Release(); Value = 0f; return; }

        if (Input.touchCount > 0) HandleTouches();
        else HandleMouse();

        float v = 0f;
        if (fingerId != -1)
        {
            v = Mathf.Clamp((current.x - origin.x) / Radius, -1f, 1f);
            if (Mathf.Abs(v) < 0.15f) v = 0f; // dead zone
        }

        // Keyboard (overrides when pressed).
        float k = 0f;
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.J)) k -= 1f;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.L)) k += 1f;
        Value = k != 0f ? k : v;
    }

    /// <summary>True if a press at this screen position (pixels, y up) belongs to player 2.</summary>
    public static bool IsPlayer2Side(Vector2 screenPos) => screenPos.x >= Screen.width * 0.5f;

    private bool CanStartAt(Vector2 screenPos)
    {
        var gm = GameManager.Instance;
        bool ownPhone = gm != null && gm.IsOnlineClient; // online: the whole screen is player 2's
        if (!ownPhone && !IsPlayer2Side(screenPos)) return false;
        var stick = TouchJoystick.Instance;
        var gui = new Vector2(screenPos.x, Screen.height - screenPos.y);
        return stick == null || !stick.blockedRect.Contains(gui);
    }

    private void HandleTouches()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            if (fingerId == -1 && t.phase == TouchPhase.Began && CanStartAt(t.position))
            {
                fingerId = t.fingerId;
                origin = current = t.position;
            }
            else if (t.fingerId == fingerId)
            {
                current = t.position;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) Release();
            }
        }
    }

    private void HandleMouse()
    {
        if (Input.GetMouseButtonDown(0) && CanStartAt(Input.mousePosition))
        {
            fingerId = -2;
            origin = current = Input.mousePosition;
        }
        else if (fingerId == -2)
        {
            current = Input.mousePosition;
            if (!Input.GetMouseButton(0)) Release();
        }
    }

    private void Release() => fingerId = -1;

    private void OnGUI()
    {
        if (fingerId == -1 || Event.current.type != EventType.Repaint) return;
        float r = Radius;
        var o = new Vector2(origin.x, Screen.height - origin.y);
        var old = GUI.color;
        GUI.color = new Color(1f, 0.45f, 0.45f, 0.45f);
        GUI.DrawTexture(new Rect(o.x - r, o.y - r * 0.12f, r * 2f, r * 0.24f), barTex); // slider track
        GUI.color = new Color(1f, 0.6f, 0.6f, 0.85f);
        float kr = r * 0.4f, kx = o.x + Value * r;
        GUI.DrawTexture(new Rect(kx - kr, o.y - kr, kr * 2f, kr * 2f), knobTex);
        GUI.color = old;
    }
}
