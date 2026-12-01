using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Plays the sections of Level5, the gate maze. A Gate3D is solid only in 3D, so it is walked through in 2D. A Gate2D is solid only in 2D,
// so it is walked through in 3D. Each section needs the player to switch views on the plain floor between two gates.
public class LevelFiveTests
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

    IEnumerator Switch(bool toFlat)
    {
        bool flat = DimensionManager.Mode == DimensionMode.Mode2D;
        if (flat == toFlat) yield break;
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to " + (toFlat ? "2D" : "3D") + " was refused on the plain floor at x " + bot.Position.x);
        yield return TestLevel.WaitForTransition();
    }

    [UnityTest]
    public IEnumerator TheLevelHasFivePagesAnExitSixCheckpointsAndTwelveGates()
    {
        yield return bot.Load(Scene);
        Assert.AreEqual(5, Object.FindObjectsByType<PagePickup>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(5, bot.Progress.Total);
        Assert.AreEqual(1, Object.FindObjectsByType<ExitPortal>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(6, Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(12, Object.FindObjectsByType<DimensionGate>(FindObjectsInactive.Exclude).Length);
    }

    // A wall of Gate3D at x 16 to 17. It lets the player through in 2D and stops the player in 3D.
    [UnityTest]
    public IEnumerator TheFirstWallIsWalkedThroughIn2D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(14f, 1.05f, 0f), flat: true);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Position.x >= 19f);
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(18.5f), "The 3D gate stopped the player in 2D.");
    }

    [UnityTest]
    public IEnumerator TheFirstWallStopsThePlayerIn3D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(14f, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= 19f, 0.5f);
        Assert.That(bot.Position.x, Is.LessThan(16f), "The player passed the 3D gate in 3D.");
    }

    // The second wall is a Gate2D at x 22 to 23, the other way round.
    [UnityTest]
    public IEnumerator TheSecondWallIsWalkedThroughIn3DAndStopsThePlayerIn2D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(19.5f, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Position.x >= 25f);
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(24.5f), "The 2D gate stopped the player in 3D.");
        yield return bot.Place(new Vector3(19.5f, 1.05f, 0f), flat: true);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= 25f, 0.5f);
        Assert.That(bot.Position.x, Is.LessThan(22.3f), "The player passed the 2D gate in 2D.");
    }

    [UnityTest]
    public IEnumerator ThePlayerCannotSwitchViewsWhileStandingInsideAGate()
    {
        yield return bot.Load(Scene);
        // In 2D the player can stand inside the volume of the 3D gate, and then the switch to 3D would put the capsule inside a solid.
        yield return bot.Place(new Vector3(16.5f, 1.05f, 0f), flat: true);
        Assert.IsFalse(bot.Manager.Toggle(), "The switch to 3D was allowed inside a 3D gate.");
    }

    [UnityTest]
    public IEnumerator TheFirstThreeWallsNeedTheViewsInTurnAndGivePageOne()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(13f, 1.05f, 0f), flat: true);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Position.x >= 19.5f);
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(19f));
        yield return bot.Walk(Vector2.zero, 0.2f);
        yield return Switch(false);
        yield return bot.Walk(Vector2.right, 5f, () => bot.Position.x >= 25.5f);
        Assert.AreEqual(1, bot.Progress.Collected, "The page between the first walls was not collected.");
        yield return Switch(true);
        yield return bot.Walk(Vector2.right, 5f, () => bot.Position.x >= 31f);
        Assert.AreEqual(0, bot.Respawns);
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(30f), "The third wall stopped the player in 2D.");
    }

    // The bridges. The first is solid in 2D only and the second in 3D only, with a plain island between them to switch on.
    [UnityTest]
    public IEnumerator TheTwoBridgesNeedTheViewsInTurnAndTheIslandHoldsPageTwo()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(36f, 1.05f, 0f), flat: true);
        yield return bot.Walk(Vector2.right, 6f, () => bot.Position.x >= 46f);
        Assert.AreEqual(0, bot.Respawns, "The player fell from the first bridge in 2D.");
        Assert.AreEqual(1, bot.Progress.Collected, "The page on the island was not collected.");
        yield return bot.Walk(Vector2.zero, 0.2f);
        yield return Switch(false);
        yield return bot.Walk(Vector2.right, 6f, () => bot.Position.x >= 56f);
        Assert.AreEqual(0, bot.Respawns, "The player fell from the second bridge in 3D.");
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(55f));
    }

    [UnityTest]
    public IEnumerator TheFirstBridgeDoesNotExistIn3D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(36f, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Respawns > 0 || bot.Position.x >= 45f, 0.5f);
        Assert.Greater(bot.Respawns, 0, "The player crossed the first pit in 3D.");
    }

    [UnityTest]
    public IEnumerator TheSecondBridgeDoesNotExistIn2D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(46f, 1.05f, 0f), flat: true);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Respawns > 0 || bot.Position.x >= 55f, 0.5f);
        Assert.Greater(bot.Respawns, 0, "The player crossed the second pit in 2D.");
    }

    // The stair of Gate2D steps leads to a ledge, and a Gate2D wall on the ledge is passed in 3D.
    [UnityTest]
    public IEnumerator TheStairIsClimbedIn2DAndTheLedgeWallIsPassedIn3D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(58.5f, 1.05f, 0f), flat: true);
        yield return bot.Walk(Vector2.right, 6f, () => bot.Position.x >= 67f && bot.Player.IsGrounded, 0.5f);
        Assert.That(bot.Position.y, Is.GreaterThan(3.9f), "The stair did not lead onto the ledge.");
        yield return bot.Walk(Vector2.right, 4f, () => bot.Position.x >= 69.5f);
        yield return bot.Walk(Vector2.right, 2f, () => false);
        Assert.That(bot.Position.x, Is.LessThan(70.3f), "The player passed the 2D wall on the ledge in 2D.");
        yield return Switch(false);
        yield return bot.Walk(Vector2.right, 6f, () => bot.Progress.Collected >= 1);
        Assert.AreEqual(1, bot.Progress.Collected, "The page on the ledge was not collected.");
        Assert.AreEqual(0, bot.Respawns);
    }

    [UnityTest]
    public IEnumerator TheLedgeCannotBeClimbedIn3D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(58.5f, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 6f, () => bot.Position.y > 2.5f, 0.5f);
        Assert.That(bot.Position.y, Is.LessThan(2.5f), "The ledge was climbed in 3D without the stair.");
    }

    // The last three walls, 3D gate, 2D gate, 3D gate, with the exit behind them.
    [UnityTest]
    public IEnumerator TheLastWallsNeedTheViewsInTurnAndTheExitNeedsEveryPage()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(80f, 1.05f, 0f), flat: true);
        yield return bot.Walk(Vector2.right, 5f, () => bot.Position.x >= 88f);
        Assert.AreEqual(1, bot.Progress.Collected, "The page after the first of the last walls was not collected.");
        yield return bot.Walk(Vector2.zero, 0.2f);
        yield return Switch(false);
        yield return bot.Walk(Vector2.right, 5f, () => bot.Position.x >= 93f);
        Assert.AreEqual(2, bot.Progress.Collected, "The page after the second of the last walls was not collected.");
        yield return Switch(true);
        yield return bot.Walk(Vector2.right, 5f, () => bot.Position.x >= 97.5f);
        Assert.AreEqual(0, bot.Respawns);
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(97f), "The last wall stopped the player in 2D.");

        yield return bot.Walk(Vector2.right, 3f, () => bot.ExitRefusals > 0);
        Assert.Greater(bot.ExitRefusals, 0, "The exit did not refuse a player with missing pages.");
        for (int i = 0; i < 3; i++) bot.Progress.Collect();
        yield return bot.Place(new Vector3(97.5f, 1.05f, 0f), flat: true);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Progress.IsComplete);
        Assert.IsTrue(bot.Progress.IsComplete, "The exit did not open with every page.");
    }

    [UnityTest]
    public IEnumerator TheLastWallsStopAPlayerWhoNeverSwitches()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(80f, 1.05f, 0f), flat: true);
        yield return bot.Walk(Vector2.right, 8f, () => bot.Position.x >= 99f);
        Assert.That(bot.Position.x, Is.LessThan(91f), "The player got through the 2D wall without switching to 3D.");
    }

    // The other walls that are solid in 3D, tried in 3D where they must stop the player.
    IEnumerator WalkAtTheWallIn3D(float startX, float wallX)
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(startX, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= wallX + 1.5f, 0.5f);
        Assert.That(bot.Position.x, Is.LessThan(wallX), "The player passed the 3D wall at x " + wallX + " in 3D.");
    }

    [UnityTest]
    public IEnumerator TheThirdWallStopsThePlayerIn3D() => WalkAtTheWallIn3D(26f, 28f);

    [UnityTest]
    public IEnumerator TheFirstOfTheLastWallsStopsThePlayerIn3D() => WalkAtTheWallIn3D(81.5f, 84f);

    [UnityTest]
    public IEnumerator TheLastWallStopsThePlayerIn3D() => WalkAtTheWallIn3D(93f, 95f);

    // The tests above stand in lane 0, so this one tries every lane. A wall that missed a lane would let the player walk around it.
    [UnityTest]
    public IEnumerator TheFirstTwoWallsStopThePlayerInEveryLaneInTheWrongView()
    {
        yield return bot.Load(Scene);
        for (int lane = 0; lane < 5; lane++)
        {
            yield return bot.Place(new Vector3(14f, 1.05f, lane), flat: false);
            yield return bot.Walk(Vector2.right, 2.5f, () => bot.Position.x >= 18f, 0.5f);
            Assert.That(bot.Position.x, Is.LessThan(16f), "The 3D wall at x 16 was passed in 3D in lane " + lane + ".");
            yield return bot.Place(new Vector3(19.5f, 1.05f, lane), flat: true);
            yield return bot.Walk(Vector2.right, 2.5f, () => bot.Position.x >= 24f, 0.5f);
            Assert.That(bot.Position.x, Is.LessThan(22.3f), "The 2D wall at x 22 was passed in 2D in lane " + lane + ".");
        }
    }

    [UnityTest]
    public IEnumerator EveryGateCoversAllFiveLanes()
    {
        yield return bot.Load(Scene);
        foreach (var gate in Object.FindObjectsByType<DimensionGate>(FindObjectsInactive.Exclude))
        {
            var box = gate.GetComponentInChildren<Collider>();
            Assert.IsNotNull(box, gate.name + " has no collider.");
            Assert.That(box.bounds.min.z, Is.LessThanOrEqualTo(-0.4f), gate.name + " does not reach lane 0.");
            Assert.That(box.bounds.max.z, Is.GreaterThanOrEqualTo(4.4f), gate.name + " does not reach lane 4.");
        }
    }

    // Walks right until x, then checks that the player got there and did not fall or touch a spike. A Walk that runs out of time is silent,
    // so without this a stalled player would only fail later at an unrelated page.
    IEnumerator ReachX(float x, string where, float seconds)
    {
        yield return bot.Walk(Vector2.right, seconds, () => bot.Position.x >= x || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "The player fell or was hit on the way to the " + where + ".");
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(x - 0.05f), "The player stopped at x " + bot.Position.x + " before the " + where + ".");
    }

    // Plays the whole level from the start to the exit in one go, so a seam between two sections cannot be broken without a test failing.
    [UnityTest]
    public IEnumerator TheWholeLevelCanBePlayedFromTheStartToTheExit()
    {
        yield return bot.Load(Scene);
        // Walls A to C. 2D for the Gate3D walls and 3D for the Gate2D wall between them, switching on the plain floor.
        yield return Switch(true);
        yield return ReachX(19.5f, "x 19.5", 8f);
        yield return Switch(false);
        yield return ReachX(25.5f, "x 25.5", 8f);
        Assert.AreEqual(1, bot.Progress.Collected, "Page 1 was not collected between the walls.");
        yield return Switch(true);
        yield return ReachX(35f, "x 35", 8f);
        // The pit with the 2D bridge, the island with page 2, then the pit with the 3D bridge.
        yield return ReachX(46f, "x 46", 10f);
        Assert.AreEqual(2, bot.Progress.Collected, "Page 2 was not collected on the island.");
        yield return Switch(false);
        yield return ReachX(57f, "x 57", 8f);
        // The 2D stair up to the ledge, then the 3D pass through the wall on the ledge and page 3.
        yield return Switch(true);
        yield return bot.Walk(Vector2.right, 8f, () => bot.Position.x >= 67f && bot.Player.IsGrounded, 0.5f);
        Assert.That(bot.Position.y, Is.GreaterThan(3.9f), "The stair did not lead onto the ledge.");
        yield return ReachX(69.5f, "x 69.5", 4f);
        yield return Switch(false);
        yield return bot.Walk(Vector2.right, 6f, () => bot.Progress.Collected >= 3);
        Assert.AreEqual(3, bot.Progress.Collected, "Page 3 was not collected on the ledge.");
        yield return bot.Walk(Vector2.right, 8f, () => bot.Position.x >= 82f && bot.Player.IsGrounded);
        // The last three walls.
        yield return Switch(true);
        yield return ReachX(88f, "x 88", 8f);
        yield return Switch(false);
        yield return ReachX(93f, "x 93", 6f);
        yield return Switch(true);
        yield return bot.Walk(Vector2.right, 10f, () => bot.Progress.IsComplete);
        Assert.AreEqual(0, bot.Respawns, "The player fell during the run.");
        Assert.AreEqual(5, bot.Progress.Collected, "Not every page was collected on the way.");
        Assert.IsTrue(bot.Progress.IsComplete, "The exit did not open at the end of the run.");
    }
}
