using UnityEngine;

/// <summary>
/// Plays the 4-direction walk cycle from the runner atlas (Resources/Characters/RunnerWalk:
/// 4 x 4 cells, rows top to bottom = down, up, left, right; 4 walk frames each, frame 0 = standing).
/// Facing and animation speed come from how the object actually moves, so it works for the
/// physics-driven runner and the script-driven taggers alike.
///
/// Taggers also get a shirt layer: a second sprite (Resources/Characters/RunnerShirtMask) drawn on
/// top and tinted, so they wear the tagger colour instead of the runner's blue.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class CharacterAnimator : MonoBehaviour
{
    public const string BodySheetPath = "Characters/RunnerWalk";
    public const string ShirtMaskPath = "Characters/RunnerShirtMask";
    private const int Columns = 4, Rows = 4;

    public enum Facing { Down = 0, Up = 1, Left = 2, Right = 3 }

    [Tooltip("Atlas pixels per world unit before the object's scale (40 at scale 0.2 = about 1.2 units tall).")]
    public float pixelsPerUnit = 40f;
    [Tooltip("World distance walked per animation frame. Smaller = faster steps.")]
    public float strideLength = 0.32f;
    public Facing facing = Facing.Down;

    private static Sprite[] bodyFrames, shirtFrames;
    private static float cachedPpu;

    private SpriteRenderer body;
    private SpriteRenderer shirt;
    private Vector3 lastPosition;
    private float phase;
    private float movingTimer;

    public bool HasFrames => bodyFrames != null;
    public bool HasShirtLayer => shirt != null;

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        LoadFrames(pixelsPerUnit);
        lastPosition = transform.position;
        ShowFrame(0);
    }

    // This project has "Enter Play Mode Options" with domain reload OFF, so statics survive between
    // Play sessions while the runtime-created sprites they point to are destroyed when Play stops.
    // Clear the cache at the start of every session; otherwise the characters render invisible.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        bodyFrames = shirtFrames = null;
        cachedPpu = 0f;
    }

    private static bool CacheAlive(Sprite[] frames) => frames != null && frames.Length > 0 && frames[0] != null;

    private static void LoadFrames(float ppu)
    {
        if (CacheAlive(bodyFrames) && Mathf.Approximately(cachedPpu, ppu)) return;
        bodyFrames = Slice(Resources.Load<Texture2D>(BodySheetPath), ppu);
        shirtFrames = Slice(Resources.Load<Texture2D>(ShirtMaskPath), ppu);
        cachedPpu = ppu;
        if (bodyFrames == null) Debug.LogWarning($"CharacterAnimator: Resources/{BodySheetPath} not found; keeping the scene sprite.");
    }

    private static Sprite[] Slice(Texture2D sheet, float ppu)
    {
        if (sheet == null) return null;
        sheet.filterMode = FilterMode.Point;
        int cw = sheet.width / Columns, ch = sheet.height / Rows;
        var frames = new Sprite[Columns * Rows];
        for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Columns; col++)
            {
                // Texture rows start at the bottom; atlas rows are listed from the top.
                var rect = new Rect(col * cw, sheet.height - (row + 1) * ch, cw, ch);
                frames[row * Columns + col] = Sprite.Create(sheet, rect, new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            }
        return frames;
    }

    /// <summary>Adds the tintable shirt layer (taggers).</summary>
    public void EnableShirtLayer()
    {
        if (shirt != null || shirtFrames == null) return;
        var go = new GameObject("Shirt");
        go.transform.SetParent(transform, false);
        shirt = go.AddComponent<SpriteRenderer>();
        shirt.sharedMaterial = body.sharedMaterial;
        shirt.sortingLayerID = body.sortingLayerID;
        shirt.sortingOrder = body.sortingOrder + 1;
        ShowFrame(0);
    }

    public void SetShirtColor(Color color)
    {
        if (shirt != null) shirt.color = color;
    }

    /// <summary>Stand still facing the given way (used after teleports / restarts).</summary>
    public void ResetPose(Facing newFacing)
    {
        facing = newFacing;
        phase = 0f;
        movingTimer = 0f;
        lastPosition = transform.position;
        ShowFrame(0);
    }

    private void LateUpdate()
    {
        if (bodyFrames == null) return;

        Vector3 p = transform.position;
        Vector2 delta = p - lastPosition;
        lastPosition = p;
        float distance = delta.magnitude;

        if (distance > 1.5f)
        {
            // Teleported (tagged / restarted): don't count it as a step.
            phase = 0f;
            movingTimer = 0f;
        }
        else if (distance > 0.0005f)
        {
            float ax = Mathf.Abs(delta.x), ay = Mathf.Abs(delta.y);
            if (ax > ay * 1.2f) facing = delta.x < 0f ? Facing.Left : Facing.Right;
            else if (ay > ax * 1.2f) facing = delta.y > 0f ? Facing.Up : Facing.Down;
            // (near-diagonal: keep the current facing so it doesn't flicker)

            phase += distance / Mathf.Max(0.01f, strideLength);
            movingTimer = 0.12f; // physics moves the runner in fixed steps; bridge frames with no step
        }
        else
        {
            movingTimer -= Time.deltaTime;
        }

        int frame = movingTimer > 0f ? Mathf.FloorToInt(phase) % Columns : 0;
        ShowFrame(frame);

        if (shirt != null) shirt.enabled = body.enabled;
    }

    private void ShowFrame(int frame)
    {
        if (bodyFrames == null) return;
        int i = (int)facing * Columns + frame;
        if (bodyFrames[i] == null) return; // never swap the visible sprite for a destroyed one
        body.sprite = bodyFrames[i];
        if (shirt != null && shirtFrames != null) shirt.sprite = shirtFrames[i];
    }
}
