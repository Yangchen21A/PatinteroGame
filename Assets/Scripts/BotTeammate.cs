using UnityEngine;

/// <summary>
/// AI teammate ("kakampi") that helps the real runner cross the guarded lines.
///
/// How it helps: taggers chase whichever runner is closest to their own line (see Tagger.decoy).
/// The bot walks to the line the player has to cross next and waits just outside the tagger's reach,
/// on the opposite side of the court from the player. While the player waits in the safe gap,
/// the bot is the closer runner, so the tagger slides over to the bot and leaves the player's side
/// open. When the player dashes, the tagger switches back, but it has to travel across the line first.
///
/// The bot can't be tagged and doesn't score: it is only a helper (Settings > Bot teammate).
/// </summary>
public class BotTeammate : MonoBehaviour
{
    [Tooltip("Walking speed (world units per second).")]
    public float speed = 3.4f;
    [Tooltip("How far from the line the bot waits. Keep it above the tag distance so it looks believable.")]
    public float baitDistance = 0.95f;
    [Tooltip("How far left/right of the centre line the bot baits the tagger.")]
    public float sideOffset = 3.8f; // beyond the house walls (x +/-3) but still on the lines (x +/-5)

    // Set by GameManager.
    [HideInInspector] public Transform player;
    [HideInInspector] public float[] lineYs = new float[0]; // horizontal guard lines, ascending
    [HideInInspector] public float centerX;
    [HideInInspector] public Rect area;                     // where the bot may walk

    private Vector3 home;
    private int side = 1; // +1 = right of centre, -1 = left

    private void Awake() => home = transform.position;

    public void SetHome(Vector3 position)
    {
        home = position;
        ResetToHome();
    }

    public void ResetToHome()
    {
        transform.position = home;
        side = home.x >= centerX ? 1 : -1;
        if (TryGetComponent(out CharacterAnimator anim)) anim.ResetPose(CharacterAnimator.Facing.Up);
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (player == null || gm == null || !GameManager.IsSimulating || lineYs.Length == 0) return;

        Vector2 p = player.position;
        bool up = gm.HeadingUp;

        // Always bait on the side away from the player (with a dead zone so it doesn't flip-flop at the centre).
        float rel = p.x - centerX;
        if (rel > 0.6f) side = -1;
        else if (rel < -0.6f) side = 1;

        Vector2 goal;
        if (TryNextLine(p.y, up, out float lineY))
        {
            float dir = up ? 1f : -1f;
            goal = new Vector2(centerX + side * sideOffset, lineY - dir * baitDistance);
        }
        else
        {
            // The player is past every line (going into the house or back at the start): wait at the side,
            // already in place for the first line of the way back, and never up against the house.
            float lowest = lineYs[0] - baitDistance, highest = lineYs[lineYs.Length - 1] + baitDistance;
            goal = new Vector2(centerX + side * sideOffset, Mathf.Clamp(p.y, lowest, highest));
        }

        goal.x = Mathf.Clamp(goal.x, area.xMin, area.xMax);
        goal.y = Mathf.Clamp(goal.y, area.yMin, area.yMax);

        Vector3 pos = transform.position;
        Vector2 next = Vector2.MoveTowards(pos, goal, speed * Time.deltaTime);
        transform.position = new Vector3(next.x, next.y, pos.z);
    }

    /// <summary>The next guard line the player still has to cross in the current direction.</summary>
    private bool TryNextLine(float playerY, bool up, out float lineY)
    {
        if (up)
        {
            for (int i = 0; i < lineYs.Length; i++)
                if (lineYs[i] > playerY) { lineY = lineYs[i]; return true; }
        }
        else
        {
            for (int i = lineYs.Length - 1; i >= 0; i--)
                if (lineYs[i] < playerY) { lineY = lineYs[i]; return true; }
        }
        lineY = 0f;
        return false;
    }
}
