using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Plays Level8, "The Grimoire", the hardest level so far. It adds sweepers, bars of four hazards that move across the lanes. In 3D a sweeper kills only
// in the lane it is in at that moment, so the player crosses its four blocks right behind it, when it moves away. In 2D a sweeper is a wall of hazards
// that is too wide to jump. The level has only 4 checkpoints in 124 blocks, and it also uses weave fields, a chain of two walls, and two ferries.
public class LevelEightTests
{
    const string Scene = "Level8";

    // The first x of each weave field and the lower one of its two lanes that are free of hazards.
    static readonly float[] FieldX = { 28f, 36f };
    static readonly int[] SafeLow = { 3, 0 };

    LevelBot bot;

    [SetUp]
    public void SetUp() => bot = new LevelBot();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return bot.Unload();
    }

    static MovingPlatform Platform(string name) => GameObject.Find(name).GetComponent<MovingPlatform>();

    IEnumerator SwitchView(string where)
    {
        Assert.IsTrue(bot.Manager.Toggle(), "The switch of the view was refused " + where + ".");
        yield return TestLevel.WaitForTransition();
    }

    // Waits until the bar has just passed a lane going up or down, which is the moment to cross behind it.
    IEnumerator WaitForSweeper(string name, bool goingUp, float z)
    {
        var bar = Platform(name);
        yield return bot.WaitFor(() => goingUp ? bar.transform.position.z >= z && bar.Delta.z > 0f : bar.transform.position.z <= z && bar.Delta.z < 0f, 12f, name + " to pass z " + z);
    }

    // Walks across a sweeper behind its back. A bar that goes up is crossed in lane 0 and a bar that goes down in lane 4.
    IEnumerator CrossBehind(string name, bool goingUp, float untilX)
    {
        yield return bot.ToLane(goingUp ? 0f : 4f);
        yield return WaitForSweeper(name, goingUp, goingUp ? 1.6f : 2.4f);
        yield return bot.ReachX(untilX, "behind " + name, 4f);
    }

    [UnityTest]
    public IEnumerator TheLevelHasFivePagesAFinishFourCheckpointsFiveSweepersAndTwoFerries()
    {
        yield return bot.Load(Scene);
        Assert.AreEqual(5, Object.FindObjectsByType<PagePickup>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(5, bot.Progress.Total);
        Assert.AreEqual(1, Object.FindObjectsByType<ExitPortal>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(4, Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude).Length);
        int sweepers = 0, ferries = 0;
        foreach (var platform in Object.FindObjectsByType<MovingPlatform>(FindObjectsInactive.Exclude))
        {
            if (platform.name.StartsWith("Sweeper")) { sweepers++; Assert.AreEqual(4, platform.GetComponentsInChildren<DeathZone>().Length, platform.name + " is not a bar of four hazards."); }
            else if (platform.name.StartsWith("Platform_Ferry")) ferries++;
        }
        Assert.AreEqual(5, sweepers);
        Assert.AreEqual(2, ferries);
    }

    // A bar that moves along Z has to kill only where it is, so each of its hazards limits its depth to its lane in 3D.
    [UnityTest]
    public IEnumerator EverySweeperHazardKillsOnlyInItsLaneIn3D()
    {
        yield return bot.Load(Scene);
        foreach (var platform in Object.FindObjectsByType<MovingPlatform>(FindObjectsInactive.Exclude))
        {
            if (!platform.name.StartsWith("Sweeper")) continue;
            foreach (var zone in platform.GetComponentsInChildren<DeathZone>()) Assert.IsTrue(zone.LimitsDepthIn3D, platform.name + " has a hazard that kills in every lane.");
        }
    }

    [UnityTest]
    public IEnumerator ASweeperKillsAPlayerWhoWalksIntoItsLaneIn3D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(11.2f, 1.05f, 2f), flat: false);
        yield return WaitForSweeper("Sweeper_A1", true, 1.2f);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Respawns > 0 || bot.Position.x > 17f);
        Assert.Greater(bot.Respawns, 0, "The sweeper did not kill a player who walked into the lane it was in.");
    }

    // A player who stands still must be killed when the bar moves into the lane, as the docs say. The overlap then starts from the moving trigger.
    [UnityTest]
    public IEnumerator ASweeperKillsAPlayerWhoStandsStillInItsPath()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(13.5f, 1.05f, 2f), flat: false);
        yield return bot.WaitFor(() => bot.Respawns > 0, 6f, "the sweeper to reach a player who stands still in lane 2");
        Assert.Greater(bot.Respawns, 0);
    }

    [UnityTest]
    public IEnumerator ASweeperIsAWallOfHazardsIn2D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(10.5f, 1.05f, 2f), flat: true);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Respawns > 0 || bot.Position.x > 17f, 0.5f);
        Assert.Greater(bot.Respawns, 0, "A player crossed the four blocks of a sweeper in 2D.");
    }

    [UnityTest]
    public IEnumerator TheFirstTwoSweepersAreCrossedBehindTheirBacksAndGivePageOne()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(10.5f, 1.05f, 0f), flat: false);
        yield return CrossBehind("Sweeper_A1", true, 17.8f);
        Assert.AreEqual(0, bot.Respawns, "The player was hit while crossing the first sweeper behind its back.");
        Assert.AreEqual(1, bot.Progress.Collected, "Page 1 was not collected between the bars.");
        yield return CrossBehind("Sweeper_A2", false, 25.0f);
        Assert.AreEqual(0, bot.Respawns, "The player was hit while crossing the second sweeper behind its back.");
    }

    [UnityTest]
    public IEnumerator TheLastThreeSweepersAreCrossedBehindTheirBacks()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(70.5f, 1.05f, 0f), flat: false);
        yield return CrossBehind("Sweeper_E1", true, 77.0f);
        yield return CrossBehind("Sweeper_E2", false, 83.0f);
        Assert.AreEqual(1, bot.Progress.Collected, "Page 4 was not collected between the bars.");
        yield return CrossBehind("Sweeper_E3", true, 89.5f);
        Assert.AreEqual(0, bot.Respawns, "The player was hit while crossing the three sweepers.");
    }

    IEnumerator WalkField(int field, float lane, bool flat)
    {
        float x = FieldX[field];
        yield return bot.Place(new Vector3(x - 1.5f, 1.05f, lane), flat);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Position.x >= x + 5.5f || bot.Respawns > 0);
    }

    [UnityTest]
    public IEnumerator EveryWeaveFieldCanBeWalkedThroughItsCorridorAndKillsInTheLaneNextToItAndIn2D()
    {
        yield return bot.Load(Scene);
        for (int f = 0; f < FieldX.Length; f++)
        {
            foreach (float lane in new[] { SafeLow[f], SafeLow[f] + 0.5f, SafeLow[f] + 1f })
            {
                yield return WalkField(f, lane, false);
                Assert.AreEqual(0, bot.Respawns, $"Field {f + 1} killed a player in its corridor at lane {lane}.");
            }
            foreach (int lane in new[] { SafeLow[f] - 1, SafeLow[f] + 2 })
            {
                if (lane < 0 || lane > 4) continue;
                yield return WalkField(f, lane, false);
                Assert.Greater(bot.Respawns, 0, $"Field {f + 1} did not kill a player in lane {lane}.");
            }
            yield return WalkField(f, SafeLow[f], true);
            Assert.Greater(bot.Respawns, 0, $"Field {f + 1} did not kill a player in 2D.");
        }
    }

    [UnityTest]
    public IEnumerator TheTwoWallsNeedTheViewsInTurnAndTheHazardBetweenThemIsJumpedIn2D()
    {
        yield return bot.Load(Scene);
        // The first wall is solid in 3D, so it is walked through in 2D.
        yield return bot.Place(new Vector3(42.7f, 1.05f, 2f), flat: false);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= 46f, 0.6f);
        Assert.That(bot.Position.x, Is.LessThan(44.0f), "The player passed the first wall in 3D.");
        yield return bot.Place(new Vector3(42.7f, 1.05f, 2f), flat: true);
        yield return bot.WalkOverHazards(new[] { 47.5f }, 6f, () => bot.Position.x >= 49.0f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "The hazard between the walls could not be jumped over.");
        Assert.AreEqual(1, bot.Progress.Collected, "Page 2 was not collected between the walls.");
        // The second wall is solid in 2D, so it is walked through in 3D.
        yield return bot.Place(new Vector3(48.7f, 1.05f, 2f), flat: true);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= 52f, 0.6f);
        Assert.That(bot.Position.x, Is.LessThan(50.0f), "The player passed the second wall in 2D.");
        yield return bot.Place(new Vector3(48.7f, 1.05f, 2f), flat: false);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= 52f);
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(51.9f), "The player could not pass the second wall in 3D.");
    }

    // The ferry stays at a dock for only 0.6 seconds, and the player needs about 0.5 seconds to walk on. So the player starts when the ferry is
    // 1.6 blocks from the dock and still coming, which is about half a second before it arrives, and not when it is already at the dock.
    IEnumerator WaitForFerryComing(MovingPlatform ferry, float dockX)
    {
        yield return bot.WaitFor(() => ferry.transform.position.x <= dockX + 2.6f && ferry.Delta.x < 0f, 20f, ferry.name + " to come to the near dock");
    }

    IEnumerator Ferry(string name, float dockX, float landingX, bool flat)
    {
        var ferry = Platform(name);
        yield return bot.Place(new Vector3(dockX - 1.5f, 1.05f, 2f), flat);
        yield return WaitForFerryComing(ferry, dockX);
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.x >= dockX + 0.9f && bot.Player.IsGrounded);
        yield return bot.Walk(Vector2.zero, 9f, () => ferry.transform.position.x >= dockX + 8.8f);
        Assert.AreEqual(0, bot.Respawns, "The player fell off " + name + ".");
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= landingX);
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(landingX - 0.05f), "The player did not get off " + name + ".");
    }

    [UnityTest]
    public IEnumerator BothFerriesCarryThePlayerAcrossIn3DAndIn2D()
    {
        yield return bot.Load(Scene);
        yield return Ferry("Platform_FerryA", 56f, 67f, false);
        Assert.AreEqual(1, bot.Progress.Collected, "The page over ferry A was not collected in 3D.");
        yield return Ferry("Platform_FerryB", 94f, 105f, true);
        Assert.AreEqual(2, bot.Progress.Collected, "The page over ferry B was not collected in 2D.");
    }

    [UnityTest]
    public IEnumerator TheWidePitsCannotBeJumped()
    {
        yield return bot.Load(Scene);
        foreach (float x in new[] { 54.5f, 92.5f })
        {
            yield return bot.Place(new Vector3(x, 1.05f, 2f), flat: false);
            yield return bot.Walk(Vector2.right, 4f, () => bot.Respawns > 0 || bot.Position.x > x + 14f, 0.45f);
            Assert.Greater(bot.Respawns, 0, "The player crossed a wide pit by jumping from x " + x + ".");
        }
    }

    // Plays the whole level from the start to the exit in one go, so a seam between two sections cannot be broken without a test failing.
    [UnityTest, Category("WholeLevel")]
    public IEnumerator TheWholeLevelCanBePlayedFromTheStartToTheExit()
    {
        yield return bot.Load(Scene);
        // Two sweepers, each crossed behind its back, with page 1 between them.
        yield return bot.ReachX(10.5f, "the first sweeper", 6f);
        yield return CrossBehind("Sweeper_A1", true, 17.8f);
        Assert.AreEqual(1, bot.Progress.Collected, "Page 1 was not collected between the bars.");
        yield return CrossBehind("Sweeper_A2", false, 26.5f);
        // Two weave fields with corridors on opposite sides.
        yield return bot.ReachX(33.5f, "the gap between the fields", 6f);
        yield return bot.ToLane(0.5f);
        yield return bot.ReachX(42.5f, "the first wall", 6f);
        // The first wall is walked through in 2D, and the hazard behind it is jumped.
        yield return SwitchView("before the first wall");
        yield return bot.WalkOverHazards(new[] { 47.5f }, 8f, () => bot.Position.x >= 48.8f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "The hazard between the walls could not be jumped over.");
        Assert.AreEqual(2, bot.Progress.Collected, "Page 2 was not collected between the walls.");
        yield return bot.WaitFor(() => bot.Player.IsGrounded, 3f, "the landing between the walls");
        // The second wall is walked through in 3D.
        yield return SwitchView("before the second wall");
        yield return bot.ReachX(54.8f, "ferry A", 8f);
        // Ferry A.
        var ferryA = Platform("Platform_FerryA");
        yield return WaitForFerryComing(ferryA, 56f);
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.x >= 56.9f && bot.Player.IsGrounded);
        yield return bot.Walk(Vector2.zero, 9f, () => ferryA.transform.position.x >= 64.8f);
        Assert.AreEqual(0, bot.Respawns, "The player fell off ferry A.");
        yield return bot.ReachX(67.5f, "the far bank of ferry A", 4f);
        Assert.AreEqual(3, bot.Progress.Collected, "Page 3 was not collected over ferry A.");
        // Three sweepers in a row with a gap of two blocks between them, and page 4 in the second gap.
        yield return bot.ReachX(70.5f, "the sweepers", 4f);
        yield return CrossBehind("Sweeper_E1", true, 77.0f);
        yield return CrossBehind("Sweeper_E2", false, 83.0f);
        Assert.AreEqual(4, bot.Progress.Collected, "Page 4 was not collected between the bars.");
        yield return CrossBehind("Sweeper_E3", true, 89.5f);
        Assert.AreEqual(0, bot.Respawns, "The player was hit by a sweeper.");
        // Ferry B, and the walk to the exit.
        yield return bot.ReachX(92.8f, "ferry B", 4f);
        var ferryB = Platform("Platform_FerryB");
        yield return WaitForFerryComing(ferryB, 94f);
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.x >= 94.9f && bot.Player.IsGrounded);
        yield return bot.Walk(Vector2.zero, 9f, () => ferryB.transform.position.x >= 102.8f);
        Assert.AreEqual(0, bot.Respawns, "The player fell off ferry B.");
        yield return bot.ReachX(105.5f, "the far bank of ferry B", 4f);
        Assert.AreEqual(5, bot.Progress.Collected, "Page 5 was not collected over ferry B.");
        yield return bot.Walk(Vector2.right, 8f, () => bot.Progress.IsComplete);
        Assert.AreEqual(0, bot.Respawns, "The player fell or was hit during the run.");
        Assert.IsTrue(bot.Progress.IsComplete, "The exit did not open at the end of the run.");
    }
}
