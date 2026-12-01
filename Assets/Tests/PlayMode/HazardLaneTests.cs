using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// A hazard kills in 3D only in the lane of its red block, so a player who steps to another lane walks past it.
// In 2D the view is flat and the hazard kills at any depth. The tests use the hazard at x 90.5 of Level3, which stands in lane 0.
public class HazardLaneTests
{
    const string Scene = "Level3";
    const float HazardX = 90.5f;

    LevelBot bot;

    [SetUp]
    public void SetUp() => bot = new LevelBot();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return bot.Unload();
    }

    [UnityTest]
    public IEnumerator AHazardKillsAPlayerWhoWalksIntoItInItsOwnLaneIn3D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(HazardX - 3f, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Respawns > 0 || bot.Position.x > HazardX + 2f);
        Assert.Greater(bot.Respawns, 0, "The hazard did not kill a player who walked into its lane.");
    }

    // On the old trigger, which was 10 blocks deep, the player died here although the red block is in another lane.
    [UnityTest]
    public IEnumerator AHazardDoesNotKillAPlayerWhoWalksPastItInAnotherLaneIn3D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(HazardX - 3f, 1.05f, 3f), flat: false);
        yield return bot.Walk(Vector2.right, 5f, () => bot.Respawns > 0 || bot.Position.x > HazardX + 2f);
        Assert.AreEqual(0, bot.Respawns, "A hazard killed a player in a lane that its block does not cover.");
        Assert.That(bot.Position.x, Is.GreaterThan(HazardX + 1.5f), "The player did not get past the hazard.");
        Assert.That(bot.Position.z, Is.GreaterThan(2f), "The player did not stay in the other lane.");
    }

    // A player who stands next to the block, inside the long trigger, and then steps into its lane has to die.
    [UnityTest]
    public IEnumerator AHazardKillsAPlayerWhoStepsIntoItsLaneFromAnotherOneIn3D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(HazardX, 1.05f, 2.5f), flat: false);
        yield return bot.Walk(Vector2.zero, 0.5f);
        Assert.AreEqual(0, bot.Respawns, "The hazard killed a player standing in another lane.");
        yield return bot.Walk(Vector2.down, 4f, () => bot.Respawns > 0);
        Assert.Greater(bot.Respawns, 0, "The hazard did not kill a player who stepped into its lane.");
    }

    [UnityTest]
    public IEnumerator AHazardKillsAtAnyDepthIn2D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(HazardX - 3f, 1.05f, 3f), flat: true);
        yield return bot.Walk(Vector2.right, 5f, () => bot.Respawns > 0 || bot.Position.x > HazardX + 2f);
        Assert.Greater(bot.Respawns, 0, "The hazard did not kill a player who walked into it in 2D.");
    }
}
