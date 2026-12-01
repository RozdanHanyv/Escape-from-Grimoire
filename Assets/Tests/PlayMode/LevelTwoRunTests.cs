using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Plays Level2 from the start to the exit in one go, so a seam between two sections cannot be broken without a test failing.
// The section tests of LevelTwoTests start each section from a teleport, and this run shows that one section leads to the next.
public class LevelTwoRunTests
{
    const string Scene = "Level2";

    LevelBot bot;

    [SetUp]
    public void SetUp() => bot = new LevelBot();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return bot.Unload();
    }

    IEnumerator SwitchView(string where)
    {
        Assert.IsTrue(bot.Manager.Toggle(), "The switch of the view was refused " + where + ".");
        yield return TestLevel.WaitForTransition();
    }

    [UnityTest]
    public IEnumerator TheWholeLevelCanBePlayedFromTheStartToTheExit()
    {
        yield return bot.Load(Scene);
        // The hazard at the start is jumped, and then the lane wall is walked around in 3D through the open lane to the page behind it.
        yield return bot.WalkOverHazards(new[] { 6.5f }, 8f, () => bot.Position.x >= 8.5f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "The hazard at the start could not be jumped over.");
        yield return bot.Walk(new Vector2(0f, 1f), 4f, () => bot.Position.z >= 3.9f);
        yield return bot.Walk(Vector2.right, 6f, () => bot.Progress.Collected >= 1, 0.7f);
        Assert.AreEqual(1, bot.Progress.Collected, "The page behind the lane wall was not collected.");
        // The pit is crossed on the bridge of 2D.
        yield return bot.ReachX(16.5f, "pit", 8f);
        yield return SwitchView("before the pit");
        yield return bot.Walk(Vector2.right, 8f, () => bot.Position.x >= 29f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "The player fell in the pit.");
        Assert.AreEqual(2, bot.Progress.Collected, "The page after the pit was not collected.");
        // The first pedestal exists only in 3D.
        yield return bot.ReachX(30.5f, "first pedestal", 4f);
        yield return SwitchView("before the first pedestal");
        yield return bot.UsePedestal(34.5f, 2f, 3);
        Assert.AreEqual(3, bot.Progress.Collected, "The page above the first pedestal was not collected.");
        // The stair exists only in 2D.
        yield return bot.WalkOverHazards(new[] { 41.5f, 44.5f }, 12f, () => bot.Position.x >= 46f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "A hazard before the stair could not be jumped over.");
        yield return SwitchView("before the stair");
        yield return bot.Walk(Vector2.right, 12f, () => bot.Progress.Collected >= 4, 0.45f);
        Assert.AreEqual(4, bot.Progress.Collected, "The page on top of the stair was not collected.");
        // The spike field is crossed on the bridge of 2D.
        yield return bot.ReachX(62.5f, "spike bridge", 16f);
        yield return bot.Walk(Vector2.right, 1f, () => bot.Position.x >= 63.8f);
        yield return bot.Walk(Vector2.right, 1f, () => bot.Position.y > 1.9f, 0.3f);
        yield return bot.Walk(Vector2.right, 12f, () => bot.Position.x >= 76f);
        Assert.AreEqual(0, bot.Respawns, "A spike was touched on the bridge.");
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(76f), "The player did not get over the spike field.");
        // The second pedestal exists only in 3D and gives the last page.
        yield return SwitchView("before the second pedestal");
        yield return bot.UsePedestal(80.5f, 2f, 5);
        Assert.AreEqual(5, bot.Progress.Collected, "The page above the second pedestal was not collected.");
        // The hazards are jumped and the exit opens with every page.
        yield return bot.WalkOverHazards(new[] { 85.5f, 88.5f, 92.5f }, 14f, () => bot.Position.x >= 94.5f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "A hazard before the exit could not be jumped over.");
        yield return bot.Walk(Vector2.right, 6f, () => bot.Progress.IsComplete);
        Assert.AreEqual(0, bot.Respawns, "The player fell or was hit during the run.");
        Assert.IsTrue(bot.Progress.IsComplete, "The exit did not open at the end of the run.");
    }
}
