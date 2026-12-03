using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Player Movement")]
    public float moveSpeed = 4f;

    // Set by GameManager: whether the player may move, and the area it must stay inside.
    [HideInInspector] public bool canMove = true;
    [HideInInspector] public bool useBounds = false;
    [HideInInspector] public Rect bounds;

    // Solid areas (world space) the runner's feet may not enter, e.g. the house walls around the door.
    // Each rect is already grown by the feet radius, so the feet are treated as a single point.
    [HideInInspector] public Rect[] solids = new Rect[0];

    [Tooltip("Where the feet are relative to the sprite's centre (world units). Used for walls and the door.")]
    public float footOffset = -0.55f;

    public Vector2 FeetPosition => (Vector2)transform.position + new Vector2(0f, footOffset);

    // Door assist (set by GameManager): pushing up near the doorway lines the runner up with the door,
    // so they slide in instead of getting stuck on the wall beside it (hard to aim on a phone).
    [HideInInspector] public bool doorAssist;
    [HideInInspector] public float doorX;          // centre of the door
    [HideInInspector] public float doorEntranceY;  // house front (bottom of the door)
    [HideInInspector] public float doorAssistRange = 1.1f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Vector2 movement;

    public SpriteRenderer SpriteRenderer => spriteRenderer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Top-down game: no gravity, no spinning when bumping into things.
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        // Physics runs at 50 Hz but the screen at 60+ Hz: without interpolation the runner stutters.
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    private void Update()
    {
        if (!canMove)
        {
            movement = Vector2.zero;
            return;
        }

        // Keyboard (desktop) ...
        Vector2 input;
        var gm = GameManager.Instance;
        if (gm != null && gm.LocalTwoPlayer)
        {
            // 2-player mode: the arrow keys belong to player 2 (the tagger), so the runner uses WASD only.
            input = new Vector2((Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f),
                                (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f));
        }
        else input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (input.sqrMagnitude > 1f) input.Normalize();

        // ... or the on-screen joystick (Week 14: mobile touch input). Analog: a small push walks slowly.
        var stick = TouchJoystick.Instance;
        if (stick != null && stick.Active && input == Vector2.zero) input = stick.Value;

        movement = input;
    }

    private bool restoreInterpolation;
    private bool remoteDriven;

    /// <summary>
    /// Online 2-player, tagger's phone: the runner is moved by the positions the host sends,
    /// so physics and input are switched off here.
    /// </summary>
    public void SetRemoteDriven(bool on)
    {
        remoteDriven = on;
        movement = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = !on;
        rb.interpolation = on ? RigidbodyInterpolation2D.None : RigidbodyInterpolation2D.Interpolate;
        if (!on) rb.position = transform.position;
    }

    private void FixedUpdate()
    {
        if (remoteDriven) return;
        if (restoreInterpolation)
        {
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            restoreInterpolation = false;
        }

        Vector2 target = rb.position + movement * moveSpeed * Time.fixedDeltaTime;

        if (useBounds)
        {
            target.x = Mathf.Clamp(target.x, bounds.xMin, bounds.xMax);
            target.y = Mathf.Clamp(target.y, bounds.yMin, bounds.yMax);
        }

        Vector2 current = rb.position;

        if (doorAssist && movement.y > 0.1f)
        {
            float feetY = current.y + footOffset;
            float dx = doorX - target.x;
            if (feetY > doorEntranceY - 1f && feetY < doorEntranceY + 0.3f && Mathf.Abs(dx) < doorAssistRange)
                target.x = Mathf.MoveTowards(target.x, doorX, moveSpeed * Time.fixedDeltaTime);
        }

        // Walls: move one axis at a time so the runner slides along a wall instead of sticking to it.
        if (!IsBlocked(current))
        {
            if (IsBlocked(new Vector2(target.x, current.y))) target.x = current.x;
            if (IsBlocked(new Vector2(target.x, target.y))) target.y = current.y;
        }

        rb.MovePosition(target);
        rb.linearVelocity = Vector2.zero;
    }

    private bool IsBlocked(Vector2 bodyPosition)
    {
        Vector2 feet = bodyPosition + new Vector2(0f, footOffset);
        for (int i = 0; i < solids.Length; i++)
            if (solids[i].Contains(feet)) return true;
        return false;
    }

    /// <summary>Instantly moves the player (used when tagged or restarting).</summary>
    public void Teleport(Vector2 position)
    {
        movement = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        // Interpolation would visibly slide the runner from the old spot; switch it off for this jump.
        rb.interpolation = RigidbodyInterpolation2D.None;
        restoreInterpolation = true;
        rb.position = position;
        transform.position = new Vector3(position.x, position.y, transform.position.z);
        if (TryGetComponent(out CharacterAnimator anim)) anim.ResetPose(CharacterAnimator.Facing.Down);
    }
}
