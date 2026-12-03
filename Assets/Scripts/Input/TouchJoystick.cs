using UnityEngine;

/// <summary>
/// Week 14 (PT6): floating on-screen joystick for phones. Touch anywhere (outside the top bar)
/// and drag; the stick appears where the finger lands. Also works with a mouse in the editor.
/// Keyboard (WASD / arrows) keeps working on desktop.
/// </summary>
public class TouchJoystick : MonoBehaviour
{
    public static TouchJoystick Instance { get; private set; }

    /// <summary>Current stick direction, magnitude 0..1.</summary>
    public Vector2 Value { get; private set; }
    public bool Active { get; private set; }

    /// <summary>Screen area (GUI coordinates, y down) where touches must not start a joystick.</summary>
    public Rect blockedRect;

    private Vector2 origin;    // screen pixels, y up
    private Vector2 current;
    private int fingerId = -1;
    private Texture2D ringTex, knobTex;

    private float Radius => Mathf.Max(60f, Mathf.Min(Screen.width, Screen.height) * 0.12f);

    private void Awake()
    {
        Instance = this;
        ringTex = MakeCircle(128, true);
        knobTex = MakeCircle(64, false);
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    private void Update()
    {
        if (!GameManager.IsPlaying) { Release(); return; }

        if (Input.touchCount > 0) HandleTouches();
        else HandleMouse();

        if (Active)
        {
            Vector2 d = current - origin;
            Value = Vector2.ClampMagnitude(d / Radius, 1f);
            if (Value.magnitude < 0.15f) Value = Vector2.zero; // dead zone
        }
        else Value = Vector2.zero;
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
                Active = true;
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
            origin = current = Input.mousePosition;
            Active = true;
            fingerId = -2;
        }
        else if (fingerId == -2)
        {
            current = Input.mousePosition;
            if (!Input.GetMouseButton(0)) Release();
        }
    }

    private bool CanStartAt(Vector2 screenPos)
    {
        // 2-player mode: the right half of the screen belongs to player 2 (the tagger).
        var gm = GameManager.Instance;
        if (gm != null && gm.IsOnlineClient) return false; // online player 2 doesn't steer the runner
        if (gm != null && gm.LocalTwoPlayer && TwoPlayerInput.IsPlayer2Side(screenPos)) return false;
        var gui = new Vector2(screenPos.x, Screen.height - screenPos.y);
        return !blockedRect.Contains(gui);
    }

    private void Release()
    {
        Active = false;
        fingerId = -1;
        Value = Vector2.zero;
    }

    private void OnGUI()
    {
        if (!Active || Event.current.type != EventType.Repaint) return;
        float r = Radius;
        var o = new Vector2(origin.x, Screen.height - origin.y);
        var k = o + new Vector2(Value.x, -Value.y) * r;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.45f);
        GUI.DrawTexture(new Rect(o.x - r, o.y - r, r * 2, r * 2), ringTex);
        GUI.color = new Color(1f, 1f, 1f, 0.8f);
        float kr = r * 0.45f;
        GUI.DrawTexture(new Rect(k.x - kr, k.y - kr, kr * 2, kr * 2), knobTex);
        GUI.color = old;
    }

    public static Texture2D MakeCircle(int size, bool ringOnly)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        float c = (size - 1) / 2f, outer = size / 2f, inner = outer * 0.82f;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                bool on = d <= outer && (!ringOnly || d >= inner);
                px[y * size + x] = on ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }
}
