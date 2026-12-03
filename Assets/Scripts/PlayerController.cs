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
    }

    private void Update()
    {
        if (!canMove)
        {
            movement = Vector2.zero;
            return;
        }

        // Keyboard (desktop) ...
        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (input.sqrMagnitude > 1f) input.Normalize();

        // ... or the on-screen joystick (Week 14: mobile touch input). Analog: a small push walks slowly.
        var stick = TouchJoystick.Instance;
        if (stick != null && stick.Active && input == Vector2.zero) input = stick.Value;

        movement = input;
    }

    private void FixedUpdate()
    {
        Vector2 target = rb.position + movement * moveSpeed * Time.fixedDeltaTime;

        if (useBounds)
        {
            target.x = Mathf.Clamp(target.x, bounds.xMin, bounds.xMax);
            target.y = Mathf.Clamp(target.y, bounds.yMin, bounds.yMax);
        }

        rb.MovePosition(target);
        rb.linearVelocity = Vector2.zero;
    }

    /// <summary>Instantly moves the player (used when tagged or restarting).</summary>
    public void Teleport(Vector2 position)
    {
        movement = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        rb.position = position;
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }
}
