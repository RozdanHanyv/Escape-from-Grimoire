using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Plays Level6, "Hazard Garden". It has six weave fields. A field is four blocks wide and full of hazards in three of the five lanes, and the two
// lanes that are free of hazards lie next to each other. In 3D a hazard kills only in its own lane, so the player walks through the field in the
// free corridor. Two free lanes leave 1.4 blocks for the center of the capsule, which is 0.7 on each side when it walks the middle. A single free lane would leave only 0.2 on each side, which a person cannot hit.
// In 2D every hazard kills at any depth, so the field is a wall of hazards that is too wide to jump. The scene also has a wall that is solid in 3D, a bridge that exists only in 2D,
// and a single hazard that is jumped in 2D.
public class LevelSixTests
{
    const string Scene = "Level6";

    // The first x of each field and the lower one of its two lanes that are free of hazards.
    static readonly float[] FieldX = { 10f, 18f, 26f, 44f, 66f, 76f };
    static readonly int[] SafeLow = { 1, 3, 0, 2, 0, 3 };

    LevelBot bot;

    [SetUp]
    public void SetUp() => bot = new LevelBot();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return bot.Unload();
    }

    [UnityTest]
    public IEnumerator TheLevelHasFivePagesAFinishAndNineCheckpoints()
    {
        yield return bot.Load(Scene);
        Assert.AreEqual(5, Object.FindObjectsByType<PagePickup>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(5, bot.Progress.Total);
        Assert.AreEqual(1, Object.FindObjectsByType<ExitPortal>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(9, Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude).Length);
    }

    // Every field has hazards in three lanes and none in its two safe lanes, so a mistake in the build shows up here.
    [UnityTest]
    public IEnumerator EveryFieldHasHazardsInThreeLanesAndNoneInItsTwoSafeLanes()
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
                lanes[Mathf.RoundToInt(position.z)]++;
            }
            for (int lane = 0; lane < 5; lane++)
                Assert.AreEqual(lane == SafeLow[f] || lane == SafeLow[f] + 1 ? 0 : 4, lanes[lane], $"Field {f + 1} has the wrong number of hazards in lane {lane}.");
        }
    }

    // Every hazard of the level lies in a field, apart from the single one behind the wall, and each one is limited to its own lane in 3D.
    [UnityTest]
    public IEnumerator EveryHazardIsInAFieldOrIsTheSingleOneAndKillsOnlyInItsLaneIn3D()
    {
        yield return bot.Load(Scene);
        int hazards = 0;
        foreach (var zone in Object.FindObjectsByType<DeathZone>(FindObjectsInactive.Exclude))
        {
            if (zone.GetComponent<BoxCollider>().size.y > 0.6f) continue;
            hazards++;
            float x = zone.transform.position.x;
            bool inField = false;
            foreach (float first in FieldX) if (x > first && x < first + 4f) inField = true;
            Assert.IsTrue(inField || Mathf.Approximately(x, 39.5f), "A hazard at x " + x + " is outside every field.");
            Assert.IsTrue(zone.LimitsDepthIn3D, "The hazard at x " + x + " kills in every lane in 3D.");
        }
        Assert.AreEqual(6 * 12 + 1, hazards, "The level has a different number of hazards.");
    }

    // Walks a field in one lane and view, from 1.5 blocks before it to 1.5 blocks after it.
    IEnumerator WalkField(int field, float lane, bool flat)
    {
        float x = FieldX[field];
        yield return bot.Place(new Vector3(x - 1.5f, 1.05f, lane), flat);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Position.x >= x + 5.5f || bot.Respawns > 0);
    }

    // The corridor is walked in the middle of its two lanes and along each of them.
    [UnityTest]
    public IEnumerator EveryFieldCanBeWalkedThroughItsSafeCorridorIn3D()
    {
        yield return bot.Load(Scene);
        for (int f = 0; f < FieldX.Length; f++)
        {
            foreach (float lane in new[] { SafeLow[f], SafeLow[f] + 0.5f, SafeLow[f] + 1f })
            {
                yield return WalkField(f, lane, false);
                Assert.AreEqual(0, bot.Respawns, $"Field {f + 1} killed a player in its safe corridor at lane {lane}.");
                Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(FieldX[f] + 5.4f), $"The player did not get through field {f + 1}.");
            }
        }
    }

    // The lanes next to the corridor are the closest a player can come to a mistake.
    [UnityTest]
    public IEnumerator EveryFieldKillsAPlayerInTheLanesNextToItsCorridorIn3D()
    {
        yield return bot.Load(Scene);
        for (int f = 0; f < FieldX.Length; f++)
        {
            foreach (int lane in new[] { SafeLow[f] - 1, SafeLow[f] + 2 })
            {
                if (lane < 0 || lane > 4) continue;
                yield return WalkField(f, lane, false);
                Assert.Greater(bot.Respawns, 0, $"Field {f + 1} did not kill a player in lane {lane}.");
            }
        }
    }

    // In 2D every hazard kills at any depth, so the field is a wall of hazards that the jump cannot clear.
    [UnityTest]
    public IEnumerator EveryFieldKillsAPlayerWhoWalksItIn2D()
    {
        yield return bot.Load(Scene);
        for (int f = 0; f < FieldX.Length; f++)
        {
            yield return WalkField(f, SafeLow[f], true);
            Assert.Greater(bot.Respawns, 0, $"Field {f + 1} did not kill a player in 2D.");
        }
    }

    [UnityTest]
    public IEnumerator TheWallIsSolidIn3DAndCanBeWalkedThroughIn2D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(33.5f, 1.05f, 2f), flat: false);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= 37f, 0.6f);
        Assert.That(bot.Position.x, Is.LessThan(35.2f), "The player passed the wall in 3D.");
        yield return bot.Place(new Vector3(33.5f, 1.05f, 2f), flat: true);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= 37.8f);
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(37.5f), "The player could not walk through the wall in 2D.");
        Assert.AreEqual(1, bot.Progress.Collected, "The page behind the wall was not collected.");
    }

    [UnityTest]
    public IEnumerator TheBridgeIsSolidIn2DAndGoneIn3D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(52.5f, 1.05f, 2f), flat: true);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Position.x >= 63.5f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "The player fell from the bridge in 2D.");
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(63.4f));
        Assert.AreEqual(1, bot.Progress.Collected, "The page over the bridge was not collected.");
        yield return bot.Place(new Vector3(52.5f, 1.05f, 2f), flat: false);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Respawns > 0 || bot.Position.y < -1f);
        Assert.That(bot.Respawns > 0 || bot.Position.y < -1f, "The bridge was solid in 3D.");
    }

    [UnityTest]
    public IEnumerator ThePitCannotBeJumped()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(52.5f, 1.05f, 2f), flat: false);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Respawns > 0 || bot.Position.x > 64f, 0.45f);
        Assert.Greater(bot.Respawns, 0, "The player crossed the 9 block pit by jumping.");
    }

    [UnityTest]
    public IEnumerator TheSingleHazardAfterTheWallCanBeJumpedIn2D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(37.5f, 1.05f, 2f), flat: true);
        yield return bot.WalkOverHazards(new[] { 39.5f }, 5f, () => bot.Position.x >= 42f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "The single hazard could not be jumped over.");
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(41.9f));
    }

    // Plays the whole level from the start to the exit in one go, so a seam between two sections cannot be broken without a test failing.
    [UnityTest, Category("WholeLevel")]
    public IEnumerator TheWholeLevelCanBePlayedFromTheStartToTheExit()
    {
        yield return bot.Load(Scene);
        // Fields 1 to 3, one safe corridor after the other.
        yield return bot.ReachX(8.5f, "field 1", 6f);
        yield return bot.ToLane(1.5f);
        yield return bot.ReachX(16.5f, "field 2", 5f);
        yield return bot.ToLane(3.5f);
        yield return bot.ReachX(23.5f, "field 3", 5f);
        Assert.AreEqual(1, bot.Progress.Collected, "Page 1 was not collected in field 2.");
        yield return bot.ToLane(0.5f);
        yield return bot.ReachX(31.5f, "the wall", 5f);
        // The wall is solid in 3D, so the player goes through it in 2D and jumps the single hazard behind it.
        yield return bot.ReachX(34.5f, "the wall", 2f);
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 2D was refused at the wall.");
        yield return TestLevel.WaitForTransition();
        yield return bot.ReachX(37.8f, "behind the wall", 3f);
        Assert.AreEqual(2, bot.Progress.Collected, "Page 2 was not collected behind the wall.");
        yield return bot.WalkOverHazards(new[] { 39.5f }, 5f, () => bot.Position.x >= 41.8f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "The single hazard could not be jumped over.");
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 3D was refused after the hazard.");
        yield return TestLevel.WaitForTransition();
        // Field 4, then the bridge in 2D.
        yield return bot.ToLane(2.5f);
        yield return bot.ReachX(52.5f, "the bridge", 6f);
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 2D was refused before the bridge.");
        yield return TestLevel.WaitForTransition();
        yield return bot.ReachX(63.6f, "the island", 5f);
        Assert.AreEqual(3, bot.Progress.Collected, "Page 3 was not collected over the bridge.");
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 3D was refused on the island.");
        yield return TestLevel.WaitForTransition();
        // Fields 5 and 6.
        yield return bot.ToLane(0.5f);
        yield return bot.ReachX(72.5f, "field 6", 5f);
        Assert.AreEqual(4, bot.Progress.Collected, "Page 4 was not collected in field 5.");
        yield return bot.ToLane(3.5f);
        yield return bot.ReachX(83.5f, "the end of field 6", 5f);
        Assert.AreEqual(5, bot.Progress.Collected, "Page 5 was not collected in field 6.");
        yield return bot.Walk(Vector2.right, 6f, () => bot.Progress.IsComplete);
        Assert.AreEqual(0, bot.Respawns, "The player fell or was hit during the run.");
        Assert.IsTrue(bot.Progress.IsComplete, "The exit did not open at the end of the run.");
    }
}
