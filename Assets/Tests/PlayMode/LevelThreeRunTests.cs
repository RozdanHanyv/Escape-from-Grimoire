using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Plays Level3 from the start to the exit in one go, so a seam between two sections cannot be broken without a test failing.
// The section tests of LevelThreeTests start each section from a teleport, and this run shows that one section leads to the next.
public class LevelThreeRunTests
{
    const string Scene = "Level3";

    LevelBot bot;

    [SetUp]
    public void SetUp() => bot = new LevelBot();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return bot.Unload();
    }

    static MovingPlatform Platform(string name) => GameObject.Find(name).GetComponent<MovingPlatform>();

    [UnityTest]
    public IEnumerator TheWholeLevelCanBePlayedFromTheStartToTheExit()
    {
        yield return bot.Load(Scene);
        // The three hazards before the pit are jumped.
        yield return bot.WalkOverHazards(new[] { 6.5f, 10.5f, 14.5f }, 14f, () => bot.Position.x >= 19.5f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "A hazard before the pit could not be jumped.");
        // The platform over the pit carries the player across and gives page 1.
        var pit = Platform("Platform_Pit");
        yield return bot.ReachX(21.3f, "pit dock", 4f);
        yield return bot.WaitFor(() => pit.transform.position.x <= 23.2f, 14f, "the pit platform at its left end");
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.x >= 22.5f && bot.Player.IsGrounded);
        yield return bot.Walk(Vector2.zero, 9f, () => bot.Position.x >= 32.5f);
        Assert.AreEqual(0, bot.Respawns, "The player fell off the pit platform.");
        Assert.AreEqual(1, bot.Progress.Collected, "Page 1 was not collected over the pit.");
        yield return bot.ReachX(36.5f, "far side of the pit", 4f);
        // The tower lift carries the player to the high ledge and page 2.
        var tower = Platform("Lift_Tower");
        yield return bot.WaitFor(() => tower.transform.position.y <= 1.3f, 16f, "the tower lift at the bottom");
        yield return bot.ReachX(38.4f, "tower lift", 3f);
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.y > 1.4f && bot.Player.IsGrounded, 0.4f);
        Assert.Greater(bot.Position.y, 1.4f, "The player did not get on the tower lift.");
        yield return bot.Walk(Vector2.zero, 8f, () => tower.transform.position.y >= 7.7f);
        yield return bot.Walk(Vector2.right, 6f, () => bot.Progress.Collected >= 2);
        Assert.AreEqual(2, bot.Progress.Collected, "Page 2 was not collected on the high ledge.");
        // The ledge ends and the player walks down to the floor and on to the spike platform.
        yield return bot.ReachX(49.6f, "spike platform dock", 20f);
        var spikes = Platform("Platform_Spikes");
        yield return bot.WaitFor(() => spikes.transform.position.x <= 52.2f, 14f, "the spike platform at its left end");
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.y > 1.6f && bot.Player.IsGrounded, 0.4f);
        Assert.Greater(bot.Position.y, 1.6f, "The player did not get on the spike platform.");
        yield return bot.Walk(Vector2.zero, 9f, () => bot.Position.x >= 59.2f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "A spike was touched while riding.");
        Assert.AreEqual(3, bot.Progress.Collected, "Page 3 was not collected over the spikes.");
        yield return bot.ReachX(62.5f, "far side of the spikes", 4f);
        // The bridge lift carries the player onto the first tower, and the bridge is walked in 2D to page 4.
        var bridge = Platform("Lift_Bridge");
        yield return bot.ReachX(64.4f, "bridge lift", 3f);
        yield return bot.WaitFor(() => bridge.transform.position.y <= 1.3f, 16f, "the bridge lift at the bottom");
        yield return bot.ReachX(65.4f, "bridge lift", 2f);
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.y > 1.4f && bot.Player.IsGrounded, 0.4f);
        Assert.Greater(bot.Position.y, 1.4f, "The player did not get on the bridge lift.");
        yield return bot.Walk(Vector2.zero, 8f, () => bridge.transform.position.y >= 5.7f);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= 69.3f);
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 2D was refused on the tower.");
        yield return TestLevel.WaitForTransition();
        yield return bot.Walk(Vector2.right, 8f, () => bot.Progress.Collected >= 4 || bot.Position.y < 4f);
        Assert.AreEqual(4, bot.Progress.Collected, "Page 4 was not collected on the second tower.");
        // The hazard run is jumped in 2D, and then the pedestal is climbed in 3D for page 5.
        yield return bot.ReachX(87.5f, "hazard run", 14f);
        yield return bot.WalkOverHazards(new[] { 90.5f, 94.5f, 98.5f }, 12f, () => bot.Position.x >= 100f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "A hazard of the run could not be jumped over.");
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 3D was refused before the pedestal.");
        yield return TestLevel.WaitForTransition();
        yield return bot.UsePedestal(102.5f, 2f, 5);
        Assert.AreEqual(5, bot.Progress.Collected, "Page 5 was not collected from the pedestal.");
        // The exit opens with every page.
        yield return bot.Walk(Vector2.right, 8f, () => bot.Progress.IsComplete);
        Assert.AreEqual(0, bot.Respawns, "The player fell or was hit during the run.");
        Assert.IsTrue(bot.Progress.IsComplete, "The exit did not open at the end of the run.");
    }
}
