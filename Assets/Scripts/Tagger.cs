using UnityEngine;

/// <summary>
/// A Patintero guard ("tagger"). It can only move along its own line:
/// horizontal-line taggers slide left/right, the center-line tagger slides up/down.
/// It tries to stay in front of the runner.
/// </summary>
public class Tagger : MonoBehaviour
{
    public enum LineAxis { Horizontal, Vertical }

    public LineAxis axis = LineAxis.Horizontal;
    public float min;          // lowest x (horizontal) or y (vertical) it may reach
    public float max;          // highest x (horizontal) or y (vertical) it may reach
    public float speed = 2.4f;
    public Transform target;
    [Tooltip("Optional second runner (the bot teammate). The tagger follows whichever runner is closer to its line.")]
    public Transform decoy;
    [Tooltip("How much closer the other runner must be before the tagger switches to it (stops jittering).")]
    public float switchMargin = 0.15f;

    [Tooltip("Seconds of delay before reacting to the runner's movement.")]
    public float reactionTime = 0.15f;

    private Transform following;
    private float trackedTarget;
    private Vector3 homePosition;
    private SpriteRenderer ring;
    private static Sprite ringSprite;

    private void Awake()
    {
        homePosition = transform.position;
        trackedTarget = Coordinate(homePosition);
    }

    private void Update()
    {
        if (target == null || !GameManager.IsSimulating) return; // the online tagger phone only displays

        Vector3 p = transform.position;
        float current = Coordinate(p);
        float desired, moveSpeed = speed;

        if (humanControlled)
        {
            // 2-player mode: player 2 steers this tagger along its line (same top speed as the AI).
            desired = humanInput > 0f ? max : (humanInput < 0f ? min : current);
            moveSpeed = speed * Mathf.Abs(humanInput);
            trackedTarget = current; // so the AI picks up smoothly from here when control switches back
        }
        else
        {
            // Delayed tracking so a quick runner can fake the tagger out.
            float wanted = Coordinate(ChooseTarget().position);
            float lerp = reactionTime <= 0f ? 1f : Time.deltaTime / reactionTime;
            trackedTarget = Mathf.Lerp(trackedTarget, wanted, Mathf.Clamp01(lerp));
            desired = Mathf.Clamp(trackedTarget, min, max);
        }

        if (keepClear)
        {
            float clear = AvoidClearZone(desired, current, p);
            if (!Mathf.Approximately(clear, desired)) { desired = clear; moveSpeed = speed; }
        }
        float next = Mathf.MoveTowards(current, desired, moveSpeed * Time.deltaTime);

        if (axis == LineAxis.Horizontal) p.x = next; else p.y = next;
        transform.position = p;
    }

    // ---------------- Doorway rule ----------------
    // The house door is the only way in and out. Without this rule a tagger could park in front of it
    // and the runner could never leave the house. While keepClear is on (runner standing in the door,
    // plus a short grace time after stepping out) the tagger stays out of clearZone.

    [HideInInspector] public bool keepClear;
    [HideInInspector] public Rect clearZone;

    private float AvoidClearZone(float desired, float current, Vector3 position)
    {
        float lo, hi;
        if (axis == LineAxis.Horizontal)
        {
            if (position.y < clearZone.yMin || position.y > clearZone.yMax) return desired; // line not in front of the door
            lo = clearZone.xMin; hi = clearZone.xMax;
        }
        else
        {
            if (position.x < clearZone.xMin || position.x > clearZone.xMax) return desired;
            lo = clearZone.yMin; hi = clearZone.yMax;
        }
        // Outside the zone: may move freely on its own side but not into (or through) the zone.
        if (current <= lo) return Mathf.Min(desired, lo);
        if (current >= hi) return Mathf.Max(desired, hi);

        // Inside the zone: leave by the nearer edge it can actually reach.
        bool loOk = lo >= min, hiOk = hi <= max;
        if (loOk && hiOk) return current - lo < hi - current ? lo : hi;
        if (loOk) return lo;
        if (hiOk) return hi;
        return desired;
    }

    // ---------------- 2-player mode ----------------

    [HideInInspector] public bool humanControlled;
    [HideInInspector] public float humanInput; // -1..1 along the line

    private Color ringColor = Color.white;
    private bool ringShown;

    /// <summary>Marks this tagger as player 2's (white ring, always visible) or back to AI.</summary>
    public void SetHumanControlled(bool on)
    {
        if (humanControlled == on) return;
        humanControlled = on;
        if (!on) humanInput = 0f;
        RefreshRing();
    }

    private void RefreshRing()
    {
        if (ring == null) return;
        ring.enabled = ringShown || humanControlled;
        ring.color = humanControlled ? new Color(1f, 1f, 1f, 0.85f) : ringColor;
    }

    /// <summary>The runner (player or bot) closest to this tagger's line, with hysteresis.</summary>
    private Transform ChooseTarget()
    {
        if (decoy == null || !decoy.gameObject.activeInHierarchy) return following = target;
        if (following != target && following != decoy) following = target;

        float dTarget = DistanceToLine(target.position);
        float dDecoy = DistanceToLine(decoy.position);
        Transform other = following == target ? decoy : target;
        float dFollowing = following == target ? dTarget : dDecoy;
        float dOther = following == target ? dDecoy : dTarget;
        if (dOther + switchMargin < dFollowing) following = other;
        return following;
    }

    private float DistanceToLine(Vector3 v) =>
        axis == LineAxis.Horizontal ? Mathf.Abs(v.y - homePosition.y) : Mathf.Abs(v.x - homePosition.x);

    public void ResetToHome()
    {
        following = target;
        transform.position = homePosition;
        trackedTarget = Coordinate(homePosition);
        if (TryGetComponent(out CharacterAnimator anim)) anim.ResetPose(CharacterAnimator.Facing.Down);
    }

    /// <summary>
    /// Week 14 (accessibility): shows a ring the size of the tag range so players can see
    /// exactly how close is "too close", and recolours the tagger for colour-blind players.
    /// </summary>
    public void ApplyVisuals(Color color, bool showRing, float tagRadius)
    {
        // With the animated sprite only the shirt takes the colour; otherwise tint the whole sprite.
        bool hasShirt = TryGetComponent(out CharacterAnimator anim) && anim.HasShirtLayer;
        if (hasShirt) anim.SetShirtColor(color);
        if (TryGetComponent(out SpriteRenderer sr)) sr.color = hasShirt ? Color.white : color;

        if (ring == null)
        {
            if (ringSprite == null)
            {
                var tex = TouchJoystick.MakeCircle(128, true);
                ringSprite = Sprite.Create(tex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 128f);
            }
            var go = new GameObject("DangerRing");
            go.transform.SetParent(transform, false);
            ring = go.AddComponent<SpriteRenderer>();
            ring.sprite = ringSprite;
            if (sr != null)
            {
                ring.sortingLayerID = sr.sortingLayerID;
                ring.sortingOrder = sr.sortingOrder - 1;
            }
        }

        float parentScale = Mathf.Max(0.0001f, transform.lossyScale.x);
        ring.transform.localScale = Vector3.one * (tagRadius * 2f / parentScale);
        ringColor = new Color(color.r, color.g, color.b, 0.55f);
        ringShown = showRing;
        RefreshRing();
    }

    /// <summary>The y of the line this tagger guards (horizontal taggers).</summary>
    public float HomeY => homePosition.y;

    private float Coordinate(Vector3 v) => axis == LineAxis.Horizontal ? v.x : v.y;
}
