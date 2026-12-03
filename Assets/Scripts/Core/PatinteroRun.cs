/// <summary>
/// The rules of one Patintero run, separated from Unity so they can be unit tested (Week 15).
///  - The runner starts below the court heading UP.
///  - Passing beyond the far line (+ margin) scores 1 point and turns the runner around.
///  - Getting tagged costs a life and sends the runner back to the start heading UP.
///  - Reaching PointsToWin wins; running out of lives loses.
/// </summary>
public class PatinteroRun
{
    public enum Outcome { None, Point, Won, Tagged, Lost }

    public int PointsToWin { get; }
    public int Lives { get; private set; }
    public int Score { get; private set; }
    public bool HeadingUp { get; private set; } = true;
    public bool IsOver { get; private set; }
    public bool IsWon { get; private set; }

    private readonly float topGoalY;
    private readonly float bottomGoalY;

    public PatinteroRun(int lives, int pointsToWin, float bottomLineY, float topLineY, float goalMargin)
    {
        Lives = lives < 1 ? 1 : lives;
        PointsToWin = pointsToWin < 1 ? 1 : pointsToWin;
        topGoalY = topLineY + goalMargin;
        bottomGoalY = bottomLineY - goalMargin;
    }

    /// <summary>Call every frame with the runner's y position.</summary>
    public Outcome UpdateRunner(float y)
    {
        if (IsOver) return Outcome.None;
        bool crossed = HeadingUp ? y > topGoalY : y < bottomGoalY;
        if (!crossed) return Outcome.None;

        Score++;
        HeadingUp = !HeadingUp;
        if (Score >= PointsToWin)
        {
            IsOver = IsWon = true;
            return Outcome.Won;
        }
        return Outcome.Point;
    }

    /// <summary>Call when a tagger touches the runner.</summary>
    public Outcome Tag()
    {
        if (IsOver) return Outcome.None;
        Lives--;
        HeadingUp = true;
        if (Lives <= 0)
        {
            Lives = 0;
            IsOver = true;
            return Outcome.Lost;
        }
        return Outcome.Tagged;
    }
}
