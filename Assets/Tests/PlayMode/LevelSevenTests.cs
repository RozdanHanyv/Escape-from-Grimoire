using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Plays Level7, "The Long Way", the first of the hard levels. It has only five checkpoints in 114 blocks and chains the lessons of the earlier levels.
// Three weave fields with corridors that shift from side to side, a 2D bridge with two hazards on it, a chain of walls that need the views in turn,
// and two ferries over wide pits with an island between them.
public class LevelSevenTests
{
    const string Scene = "Level7";

    // The first x of each weave field and the lower one of its two lanes that are free of hazards.
    static readonly float[] FieldX = { 14f, 23f, 32f };
    static readonly int[] SafeLow = { 0, 3, 1 };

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

    [UnityTest]
    public IEnumerator TheLevelHasFivePagesAFinishFiveCheckpointsAndTwoFerries()
    {
        yield return bot.Load(Scene);
        Assert.AreEqual(5, Object.FindObjectsByType<PagePickup>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(5, bot.Progress.Total);
        Assert.AreEqual(1, Object.FindObjectsByType<ExitPortal>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(5, Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(2, Object.FindObjectsByType<MovingPlatform>(FindObjectsInactive.Exclude).Length);
    }

    // A field has hazards in three lanes and none in its two free lanes, and every hazard kills only in its lane in 3D.
    [UnityTest]
    public IEnumerator EveryWeaveFieldHasHazardsInThreeLanesAndNoneInItsTwoFreeLanes()
    {
        yield return bot.Load(Scene);
        var zones = Object.FindObjectsByType<DeathZone>(FindObjectsInactive.Exclude);
        for (int f = 0; f < FieldX.Length; f++)
        {
            var lanes = new int[5];
            foreach (var zone in zones)
            {
                var position = zone.transform.position;
                if (position.x < FieldX[f] || position.x > FieldX[f] + 4f || zone.GetComponent<BoxCollider>().size.y > 0.6f) continue;
                Assert.IsTrue(zone.LimitsDepthIn3D, "A hazard of field " + (f + 1) + " kills in every lane in 3D.");
                lanes[Mathf.RoundToInt(position.z)]++;
            }
            for (int lane = 0; lane < 5; lane++)
                Assert.AreEqual(lane == SafeLow[f] || lane == SafeLow[f] + 1 ? 0 : 4, lanes[lane], $"Field {f + 1} has the wrong number of hazards in lane {lane}.");
        }
    }

    IEnumerator WalkField(int field, float lane, bool flat)
    {
        float x = FieldX[field];
        yield return bot.Place(new Vector3(x - 1.5f, 1.05f, lane), flat);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Position.x >= x + 5.5f || bot.Respawns > 0);
    }

    [UnityTest]
    public IEnumerator EveryFieldCanBeWalkedThroughItsCorridorAndKillsInTheLaneNextToIt()
    {
        yield return bot.Load(Scene);
        for (int f = 0; f < FieldX.Length; f++)
        {
            foreach (float lane in new[] { SafeLow[f], SafeLow[f] + 0.5f, SafeLow[f] + 1f })
            {
                yield return WalkField(f, lane, false);
                Assert.AreEqual(0, bot.Respawns, $"Field {f + 1} killed a player in its corridor at lane {lane}.");
                Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(FieldX[f] + 5.4f), $"The player did not get through field {f + 1}.");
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
    public IEnumerator TheBridgeIsCrossedIn2DOverItsTwoHazardsAndIsGoneIn3D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(40.8f, 1.05f, 2f), flat: true);
        yield return bot.WalkOverHazards(new[] { 46.5f, 50.5f }, 10f, () => bot.Position.x >= 55f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "A hazard of the bridge could not be jumped over.");
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(54.5f));
        Assert.AreEqual(1, bot.Progress.Collected, "The page over the bridge was not collected.");
        yield return bot.Place(new Vector3(40.8f, 1.05f, 2f), flat: false);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Respawns > 0 || bot.Position.y < -1f);
        Assert.That(bot.Respawns > 0 || bot.Position.y < -1f, "The bridge was solid in 3D.");
    }

    [UnityTest]
    public IEnumerator TheWallsOfTheChainNeedTheViewsInTurn()
    {
        yield return bot.Load(Scene);
        // The first wall is solid in 3D, the second in 2D and the third in 3D again.
        foreach (var wall in new[] { (x: 58.5f, solidFlat: false), (x: 64.5f, solidFlat: true), (x: 70.5f, solidFlat: false) })
        {
            yield return bot.Place(new Vector3(wall.x - 1.8f, 1.05f, 2f), wall.solidFlat);
            yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= wall.x + 1.5f, 0.6f);
            Assert.That(bot.Position.x, Is.LessThan(wall.x - 0.5f), "The player passed the wall at " + wall.x + " in its solid view.");
            yield return bot.Place(new Vector3(wall.x - 1.8f, 1.05f, 2f), !wall.solidFlat);
            yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= wall.x + 1.5f);
            Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(wall.x + 1.4f), "The player could not pass the wall at " + wall.x + " in the other view.");
        }
    }

    [UnityTest]
    public IEnumerator TheHazardsBetweenTheWallsAreJumpedIn2D()
    {
        yield return bot.Load(Scene);
        foreach (float hazard in new[] { 61.5f, 73.5f })
        {
            yield return bot.Place(new Vector3(hazard - 3f, 1.05f, 2f), flat: true);
            yield return bot.WalkOverHazards(new[] { hazard }, 6f, () => bot.Position.x >= hazard + 2f || bot.Respawns > 0);
            Assert.AreEqual(0, bot.Respawns, "The hazard at " + hazard + " could not be jumped over.");
        }
    }

    IEnumerator Ferry(string name, float dockX, float landingX, float pageAfter, bool flat)
    {
        var ferry = Platform(name);
        yield return bot.Place(new Vector3(dockX - 1.5f, 1.05f, 2f), flat);
        yield return bot.WaitFor(() => ferry.transform.position.x <= dockX + 1.2f, 20f, name + " at the near dock");
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.x >= dockX + 0.9f && bot.Player.IsGrounded);
        yield return bot.Walk(Vector2.zero, 9f, () => ferry.transform.position.x >= dockX + 8.8f);
        Assert.AreEqual(0, bot.Respawns, "The player fell off " + name + ".");
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= landingX);
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(landingX - 0.05f), "The player did not get off " + name + ".");
        Assert.AreEqual(pageAfter, bot.Progress.Collected, "The page over " + name + " was not collected.");
    }

    [UnityTest]
    public IEnumerator FerryACarriesThePlayerToTheIslandIn3DAndIn2D()
    {
        yield return bot.Load(Scene);
        yield return Ferry("Platform_FerryA", 80f, 91f, 1, false);
        yield return Ferry("Platform_FerryA", 80f, 91f, 1, true);
    }

    [UnityTest]
    public IEnumerator FerryBCarriesThePlayerToTheFarSideIn3DAndIn2D()
    {
        yield return bot.Load(Scene);
        yield return Ferry("Platform_FerryB", 93f, 104f, 1, false);
        yield return Ferry("Platform_FerryB", 93f, 104f, 1, true);
    }

    [UnityTest]
    public IEnumerator TheWidePitsCannotBeJumped()
    {
        yield return bot.Load(Scene);
        foreach (float x in new[] { 77.5f, 90.5f })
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
        // The three weave fields, each with its corridor on another side.
        yield return bot.ReachX(12.5f, "field 1", 14f);
        yield return bot.ToLane(0.5f);
        yield return bot.ReachX(20.5f, "field 2", 8f);
        yield return bot.ToLane(3.5f);
        yield return bot.ReachX(29.5f, "field 3", 8f);
        Assert.AreEqual(1, bot.Progress.Collected, "Page 1 was not collected in field 2.");
        yield return bot.ToLane(1.5f);
        yield return bot.ReachX(40.8f, "the bridge", 10f);
        // The bridge exists only in 2D, with two hazards on it.
        yield return SwitchView("before the bridge");
        yield return bot.WalkOverHazards(new[] { 46.5f, 50.5f }, 10f, () => bot.Position.x >= 55f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "A hazard of the bridge could not be jumped over.");
        Assert.AreEqual(2, bot.Progress.Collected, "Page 2 was not collected over the bridge.");
        // The first wall is solid in 3D, so it is walked through in 2D, and then the hazard behind it is jumped.
        yield return bot.WaitFor(() => bot.Player.IsGrounded, 3f, "the landing behind the bridge");
        yield return bot.ReachX(58.0f - 0.5f, "the first wall", 4f);
        yield return bot.WalkOverHazards(new[] { 61.5f }, 8f, () => bot.Position.x >= 63f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "The hazard behind the first wall could not be jumped over.");
        yield return bot.WaitFor(() => bot.Player.IsGrounded, 3f, "the landing before the second wall");
        // The second wall is solid in 2D, so it is walked through in 3D.
        yield return SwitchView("before the second wall");
        yield return bot.ReachX(69.2f, "the third wall", 8f);
        Assert.AreEqual(3, bot.Progress.Collected, "Page 3 was not collected between the walls.");
        // The third wall is solid in 3D again, and the last hazard behind it is jumped in 2D.
        yield return SwitchView("before the third wall");
        yield return bot.ReachX(72.2f, "behind the third wall", 4f);
        yield return bot.WalkOverHazards(new[] { 73.5f }, 6f, () => bot.Position.x >= 75.5f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "The last hazard of the chain could not be jumped over.");
        yield return bot.ReachX(79.0f, "the first ferry", 5f);
        // Ferry A, the island, and ferry B.
        var ferryA = Platform("Platform_FerryA");
        yield return bot.WaitFor(() => ferryA.transform.position.x <= 81.2f, 20f, "ferry A at the near dock");
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.x >= 80.9f && bot.Player.IsGrounded);
        yield return bot.Walk(Vector2.zero, 9f, () => ferryA.transform.position.x >= 88.8f);
        Assert.AreEqual(0, bot.Respawns, "The player fell off ferry A.");
        yield return bot.ReachX(91.5f, "the island", 4f);
        Assert.AreEqual(4, bot.Progress.Collected, "Page 4 was not collected over ferry A.");
        var ferryB = Platform("Platform_FerryB");
        yield return bot.WaitFor(() => ferryB.transform.position.x <= 94.2f, 20f, "ferry B at the near dock");
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.x >= 93.9f && bot.Player.IsGrounded);
        yield return bot.Walk(Vector2.zero, 9f, () => ferryB.transform.position.x >= 101.8f);
        Assert.AreEqual(0, bot.Respawns, "The player fell off ferry B.");
        yield return bot.ReachX(104.5f, "the far side", 4f);
        Assert.AreEqual(5, bot.Progress.Collected, "Page 5 was not collected over ferry B.");
        yield return bot.Walk(Vector2.right, 8f, () => bot.Progress.IsComplete);
        Assert.AreEqual(0, bot.Respawns, "The player fell or was hit during the run.");
        Assert.IsTrue(bot.Progress.IsComplete, "The exit did not open at the end of the run.");
    }
}
