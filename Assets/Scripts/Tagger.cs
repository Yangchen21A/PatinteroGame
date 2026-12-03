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

    [Tooltip("Seconds of delay before reacting to the runner's movement.")]
    public float reactionTime = 0.15f;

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
        if (target == null || !GameManager.IsPlaying) return;

        // Delayed tracking so a quick runner can fake the tagger out.
        float wanted = Coordinate(target.position);
        float lerp = reactionTime <= 0f ? 1f : Time.deltaTime / reactionTime;
        trackedTarget = Mathf.Lerp(trackedTarget, wanted, Mathf.Clamp01(lerp));

        Vector3 p = transform.position;
        float current = Coordinate(p);
        float next = Mathf.MoveTowards(current, Mathf.Clamp(trackedTarget, min, max), speed * Time.deltaTime);

        if (axis == LineAxis.Horizontal) p.x = next; else p.y = next;
        transform.position = p;
    }

    public void ResetToHome()
    {
        transform.position = homePosition;
        trackedTarget = Coordinate(homePosition);
    }

    /// <summary>
    /// Week 14 (accessibility): shows a ring the size of the tag range so players can see
    /// exactly how close is "too close", and recolours the tagger for colour-blind players.
    /// </summary>
    public void ApplyVisuals(Color color, bool showRing, float tagRadius)
    {
        if (TryGetComponent(out SpriteRenderer sr)) sr.color = color;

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
        ring.color = new Color(color.r, color.g, color.b, 0.55f);
        ring.enabled = showRing;
    }

    private float Coordinate(Vector3 v) => axis == LineAxis.Horizontal ? v.x : v.y;
}
