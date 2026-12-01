using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// A gate covers the lanes of the level, but the 2D floor reaches every Z. A player who leaves the lanes in 3D and switches to 2D
// must be pulled back into the lanes, or the player walks past a Gate2D in a strip where no gate stands.
public class GateEdgeTests
{
    const string Scene = "Level5";

    LevelBot bot;

    [SetUp]
    public void SetUp() => bot = new LevelBot();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return bot.Unload();
    }

    [UnityTest]
    public IEnumerator AJumpOffTheEdgeOfTheLanesAndASwitchInTheAirDoesNotGetPastAGate2D()
    {
        yield return bot.Load(Scene);
        // The wall at x 22 is a Gate2D, so it stops the player in 2D. The player stands in lane 4 and walks to the edge of the floor.
        yield return bot.Place(new Vector3(19.5f, 1.05f, 4.0f), flat: false);
        yield return bot.Walk(new Vector2(0f, 0.3f), 2f, () => bot.Position.z >= 4.75f || bot.Respawns > 0);
        Assert.IsTrue(bot.Player.IsGrounded, "The player fell off the edge before the jump.");
        bot.Player.debugMove = new Vector2(1f, 0.5f);
        bot.Player.debugJump = true;
        yield return new WaitForSeconds(0.2f);
        Assert.Greater(bot.Position.z, 4.9f, "The player did not leave the lanes in the air, so the test shows nothing.");
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 2D was refused in the air.");
        yield return TestLevel.WaitForTransition();
        Assert.That(bot.Position.z, Is.LessThanOrEqualTo(4.5f), "The switch left the player outside the lanes.");
        yield return bot.Walk(Vector2.right, 4f, () => bot.Respawns > 0);
        Assert.That(bot.Position.x, Is.LessThan(22.3f), "The player walked through the Gate2D wall in a strip outside the lanes.");
        Assert.AreEqual(0, bot.Respawns);
    }

    [UnityTest]
    public IEnumerator ASwitchToTheFarSideOfTheLevelPullsThePlayerBackToTheEdgeOfTheLanes()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(19.5f, 3.0f, 9.0f), flat: false);
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 2D was refused in the air.");
        yield return TestLevel.WaitForTransition();
        Assert.That(bot.Position.z, Is.LessThanOrEqualTo(4.5f).And.GreaterThanOrEqualTo(3.5f), "The player was not moved to the edge of the lanes.");
        yield return bot.Place(new Vector3(19.5f, 3.0f, -6.0f), flat: false);
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 2D was refused in the air on the near side.");
        yield return TestLevel.WaitForTransition();
        Assert.That(bot.Position.z, Is.GreaterThanOrEqualTo(-0.5f).And.LessThanOrEqualTo(0.5f), "The player was not moved to the near edge of the lanes.");
    }

    [UnityTest]
    public IEnumerator ASwitchInsideTheLanesKeepsTheZOfThePlayer()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(19.5f, 1.05f, 2.0f), flat: false);
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 2D was refused on the floor.");
        yield return TestLevel.WaitForTransition();
        Assert.That(bot.Position.z, Is.EqualTo(2.0f).Within(0.01f), "A switch inside the lanes moved the player.");
    }
}
