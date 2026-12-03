using NUnit.Framework;

// Week 15 (AS3): requirements R-RULE-01..05, the core gameplay loop.
public class PatinteroRunTests
{
    // Court lines at y = -2 and y = 2, goal margin 0.5 -> scoring at y > 2.5 (up) and y < -2.5 (down).
    private static PatinteroRun NewRun(int lives = 3, int points = 6) => new PatinteroRun(lives, points, -2f, 2f, 0.5f);

    [Test]
    public void CrossingTop_ScoresAndTurnsAround()
    {
        var run = NewRun();
        Assert.AreEqual(PatinteroRun.Outcome.None, run.UpdateRunner(2.4f));
        Assert.AreEqual(PatinteroRun.Outcome.Point, run.UpdateRunner(2.6f));
        Assert.AreEqual(1, run.Score);
        Assert.IsFalse(run.HeadingUp);
    }

    [Test]
    public void StayingAboveTop_DoesNotScoreTwice()
    {
        var run = NewRun();
        run.UpdateRunner(3f);
        Assert.AreEqual(PatinteroRun.Outcome.None, run.UpdateRunner(3f));
        Assert.AreEqual(1, run.Score);
    }

    [Test]
    public void BottomDoesNotScore_WhileHeadingUp()
    {
        var run = NewRun();
        Assert.AreEqual(PatinteroRun.Outcome.None, run.UpdateRunner(-5f));
        Assert.AreEqual(0, run.Score);
    }

    [Test]
    public void ReachingPointsToWin_Wins()
    {
        var run = NewRun(points: 2);
        run.UpdateRunner(3f);
        Assert.AreEqual(PatinteroRun.Outcome.Won, run.UpdateRunner(-3f));
        Assert.IsTrue(run.IsOver);
        Assert.IsTrue(run.IsWon);
        Assert.AreEqual(PatinteroRun.Outcome.None, run.UpdateRunner(3f), "no scoring after the run is over");
    }

    [Test]
    public void Tag_LosesLifeAndResetsDirection()
    {
        var run = NewRun();
        run.UpdateRunner(3f); // now heading down
        Assert.AreEqual(PatinteroRun.Outcome.Tagged, run.Tag());
        Assert.AreEqual(2, run.Lives);
        Assert.IsTrue(run.HeadingUp);
        Assert.AreEqual(1, run.Score, "points already earned are kept");
    }

    [Test]
    public void LastLife_Loses_AndFurtherTagsIgnored()
    {
        var run = NewRun(lives: 1);
        Assert.AreEqual(PatinteroRun.Outcome.Lost, run.Tag());
        Assert.IsTrue(run.IsOver);
        Assert.IsFalse(run.IsWon);
        Assert.AreEqual(PatinteroRun.Outcome.None, run.Tag());
        Assert.AreEqual(0, run.Lives);
    }

    [Test]
    public void InvalidConstructorValues_AreClamped()
    {
        var run = new PatinteroRun(0, 0, -2f, 2f, 0.5f);
        Assert.AreEqual(1, run.Lives);
        Assert.AreEqual(1, run.PointsToWin);
    }
}
