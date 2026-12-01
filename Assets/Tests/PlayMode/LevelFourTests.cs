using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Plays the sections of Level4, the level of timed switching. Each ferry and lift runs in a lane that is 4 lanes away from the ledge the player
// stands on, so it can only be boarded in 2D, and each test first waits until the platform it needs is at the dock.
public class LevelFourTests
{
    const string Scene = "Level4";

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
    public IEnumerator TheLevelHasFivePagesAnExitSixCheckpointsAndSixMovers()
    {
        yield return bot.Load(Scene);
        Assert.AreEqual(5, Object.FindObjectsByType<PagePickup>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(5, bot.Progress.Total);
        Assert.AreEqual(1, Object.FindObjectsByType<ExitPortal>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(6, Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(6, Object.FindObjectsByType<MovingPlatform>(FindObjectsInactive.Exclude).Length);
    }

    // Tries to get on a platform in 3D from the lane 4 floor, which ends 4 blocks before the dock, and from lane 0 by jumping sideways toward lane 4.
    // Both must fail, so the platform is only reachable in 2D.
    IEnumerator TryToBoardIn3D(Vector3 start, Vector2 direction, MovingPlatform platform, System.Func<bool> atDock, float farX)
    {
        yield return bot.Place(start, flat: false);
        yield return bot.WaitFor(atDock, 20f, "the platform at its dock");
        float end = Time.time + 4f;
        float nextJump = Time.time;
        while (Time.time < end && bot.Respawns == 0 && bot.Position.x < farX)
        {
            bot.Player.debugMove = direction;
            if (Time.time >= nextJump) { bot.Player.debugJump = true; nextJump = Time.time + 0.4f; }
            yield return null;
        }
        bot.Player.debugMove = Vector2.zero;
        Assert.Greater(bot.Respawns, 0, "The player reached " + platform.name + " in 3D at " + bot.Position);
    }

    // Ferry A. The peninsula is lane 0 only and the ferry runs in lane 4, so the ferry is out of reach in 3D.
    [UnityTest]
    public IEnumerator FerryACarriesThePlayerAcrossThePitIn2D()
    {
        yield return bot.Load(Scene);
        var ferry = Platform("Platform_FerryA");
        yield return bot.Place(new Vector3(13.0f, 1.05f, 0f), flat: true);
        yield return bot.WaitFor(() => ferry.transform.position.x <= 16.2f, 14f, "the ferry at the near dock");
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.x >= 15.2f);
        // The player stands 0.5 block behind the center of the deck, so wait for the ferry itself to reach the far dock.
        yield return bot.Walk(Vector2.zero, 9f, () => ferry.transform.position.x >= 19.9f);
        Assert.AreEqual(0, bot.Respawns, "The player fell off the ferry.");
        Assert.AreEqual(1, bot.Progress.Collected, "The page above the ferry was not collected.");
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= 23f);
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(22.5f), "The player did not get off the ferry on the far side.");
        Assert.AreEqual(0, bot.Respawns);
    }

    [UnityTest]
    public IEnumerator FerryACannotBeBoardedFromLane4In3D()
    {
        yield return bot.Load(Scene);
        var ferry = Platform("Platform_FerryA");
        yield return TryToBoardIn3D(new Vector3(9.6f, 1.05f, 4f), Vector2.right, ferry, () => ferry.transform.position.x <= 16.2f, 22.5f);
    }

    [UnityTest]
    public IEnumerator FerryACannotBeBoardedFromLane0In3D()
    {
        yield return bot.Load(Scene);
        var ferry = Platform("Platform_FerryA");
        yield return TryToBoardIn3D(new Vector3(13.0f, 1.05f, 0f), new Vector2(0.5f, 1f), ferry, () => ferry.transform.position.x <= 16.2f, 22.5f);
    }

    [UnityTest]
    public IEnumerator ThePitOfFerryACannotBeJumped()
    {
        yield return bot.Load(Scene);
        var ferry = Platform("Platform_FerryA");
        yield return bot.Place(new Vector3(13.0f, 1.05f, 0f), flat: true);
        yield return bot.WaitFor(() => ferry.transform.position.x >= 19.8f, 14f, "the ferry at the far dock");
        yield return bot.Walk(Vector2.right, 4f, () => bot.Respawns > 0 || bot.Position.x > 22.5f, 0.5f);
        Assert.Greater(bot.Respawns, 0, "The player crossed the 8 block pit on foot while the ferry was away.");
    }

    // The tower lift. The tower is lane 0, the lift is lane 4, and the lift sits between the peninsula and the tower.
    [UnityTest]
    public IEnumerator TheTowerLiftCarriesThePlayerToTheTowerTopIn2D()
    {
        yield return bot.Load(Scene);
        var lift = Platform("Lift_Tower");
        yield return bot.Place(new Vector3(33.0f, 1.05f, 0f), flat: true);
        yield return bot.WaitFor(() => lift.transform.position.y <= 1.0f, 20f, "the lift at the bottom");
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.x >= 34.6f);
        yield return bot.Walk(Vector2.zero, 10f, () => lift.transform.position.y >= 5.6f);
        Assert.Greater(bot.Position.y, 5.8f, "The lift did not carry the player up.");
        yield return bot.Walk(Vector2.right, 5f, () => bot.Progress.Collected >= 1);
        Assert.AreEqual(1, bot.Progress.Collected, "The page on top of the tower was not collected.");
        Assert.AreEqual(0, bot.Respawns);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Position.x >= 43f);
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(42.5f), "The player did not get down on the far side of the tower.");
    }

    [UnityTest]
    public IEnumerator TheTowerLiftCannotBeBoardedFromLane4In3D()
    {
        yield return bot.Load(Scene);
        var lift = Platform("Lift_Tower");
        yield return TryToBoardIn3D(new Vector3(29.6f, 1.05f, 4f), Vector2.right, lift, () => lift.transform.position.y <= 1.0f, 36f);
    }

    [UnityTest]
    public IEnumerator TheTowerLiftCannotBeBoardedFromLane0In3D()
    {
        yield return bot.Load(Scene);
        var lift = Platform("Lift_Tower");
        yield return TryToBoardIn3D(new Vector3(33.0f, 1.05f, 0f), new Vector2(0.5f, 1f), lift, () => lift.transform.position.y <= 1.0f, 36f);
    }

    // Ferry B and the door. The ferry runs in lane 4, and the wall after it spans every lane but lane 2, so it blocks 2D and is passed in 3D.
    [UnityTest]
    public IEnumerator FerryBCarriesThePlayerAcrossIn2DAndTheDoorNeeds3D()
    {
        yield return bot.Load(Scene);
        var ferry = Platform("Platform_FerryB");
        yield return bot.Place(new Vector3(53.0f, 1.05f, 0f), flat: true);
        yield return bot.WaitFor(() => ferry.transform.position.x <= 56.2f, 14f, "ferry B at the near dock");
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.x >= 55.2f);
        yield return bot.Walk(Vector2.zero, 9f, () => ferry.transform.position.x >= 59.9f);
        Assert.AreEqual(0, bot.Respawns, "The player fell off ferry B.");
        yield return bot.Walk(Vector2.right, 4f, () => bot.Position.x >= 64.5f);
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(64f), "The player did not get off ferry B.");
        // In 2D the wall is a solid barrier.
        yield return bot.Walk(Vector2.right, 3f);
        Assert.That(bot.Position.x, Is.LessThan(66f), "The player walked through the wall in 2D.");
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 3D was refused in front of the wall.");
        yield return TestLevel.WaitForTransition();
        yield return bot.Walk(new Vector2(0f, 1f), 3f, () => bot.Position.z >= 1.9f);
        yield return bot.Walk(Vector2.right, 5f, () => bot.Progress.Collected >= 1);
        Assert.AreEqual(1, bot.Progress.Collected, "The page behind the door was not collected.");
        Assert.AreEqual(0, bot.Respawns);
    }

    [UnityTest]
    public IEnumerator FerryBCannotBeBoardedFromLane4In3D()
    {
        yield return bot.Load(Scene);
        var ferry = Platform("Platform_FerryB");
        yield return TryToBoardIn3D(new Vector3(49.6f, 1.05f, 4f), Vector2.right, ferry, () => ferry.transform.position.x <= 56.2f, 62.5f);
    }

    [UnityTest]
    public IEnumerator FerryBCannotBeBoardedFromLane0In3D()
    {
        yield return bot.Load(Scene);
        var ferry = Platform("Platform_FerryB");
        yield return TryToBoardIn3D(new Vector3(53.0f, 1.05f, 0f), new Vector2(0.5f, 1f), ferry, () => ferry.transform.position.x <= 56.2f, 62.5f);
    }

    [UnityTest]
    public IEnumerator TheWallBlocksLaneZeroIn3DAndTheDoorIsInLaneTwo()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(64.0f, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= 66f, 0.5f);
        Assert.That(bot.Position.x, Is.LessThan(66f), "The player passed the wall in lane 0.");
        yield return bot.Walk(new Vector2(0f, 1f), 3f, () => bot.Position.z >= 1.9f);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Position.x >= 70.5f);
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(69f), "The door in lane 2 did not let the player through.");
    }

    // Crosses the patrolling spikes the way a player does. A spike that comes toward the player is jumped, one that moves away is waited for,
    // because a jump lasts too short to pass a spike that moves in the same direction.
    IEnumerator CrossPatrols(float untilX, params MovingPlatform[] spikes)
    {
        float end = Time.time + 30f;
        while (Time.time < end && bot.Position.x < untilX && bot.Respawns == 0)
        {
            float gap = 99f;
            MovingPlatform ahead = null;
            foreach (var spike in spikes)
            {
                float distance = spike.transform.position.x - bot.Position.x;
                if (distance > -0.2f && distance < gap) { gap = distance; ahead = spike; }
            }
            var move = Vector2.right;
            if (ahead != null && gap < 6f)
            {
                if (ahead.Delta.x < -0.001f)
                {
                    if (gap <= 2.2f && bot.Player.IsGrounded) bot.Player.debugJump = true;
                }
                else if (gap < 3.2f) move = Vector2.zero;
            }
            bot.Player.debugMove = move;
            yield return null;
        }
        bot.Player.debugMove = Vector2.zero;
    }

    [UnityTest]
    public IEnumerator TheBridgeIsCrossedIn2DByJumpingTheSpikeThatComesBack()
    {
        yield return bot.Load(Scene);
        var spike = Platform("Patrol_Bridge");
        yield return bot.Place(new Vector3(73.0f, 1.05f, 0f), flat: true);
        yield return CrossPatrols(84.5f, spike);
        Assert.AreEqual(0, bot.Respawns, "The spike on the bridge could not be jumped.");
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(84f), "The player did not get over the bridge.");
        Assert.AreEqual(1, bot.Progress.Collected, "The page over the bridge was not collected.");
    }

    [UnityTest]
    public IEnumerator TheSpikeOnTheBridgeKillsAPlayerWhoJustRuns()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(73.0f, 1.05f, 0f), flat: true);
        yield return bot.Walk(Vector2.right, 5f, () => bot.Respawns > 0 || bot.Position.x >= 84.5f);
        Assert.Greater(bot.Respawns, 0, "The player ran over the bridge without meeting the spike.");
    }

    // The spike would kill the player anyway, so the spike is switched off to show that the bridge itself is only there in 2D.
    [UnityTest]
    public IEnumerator TheBridgeIsSolidIn2DAndDoesNotExistIn3DWithoutTheSpike()
    {
        yield return bot.Load(Scene);
        GameObject.Find("Patrol_Bridge").SetActive(false);
        yield return bot.Place(new Vector3(73.0f, 1.05f, 0f), flat: true);
        yield return bot.Walk(Vector2.right, 5f, () => bot.Position.x >= 84.5f);
        Assert.AreEqual(0, bot.Respawns, "The bridge did not carry the player in 2D.");
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(84f));
        yield return bot.Place(new Vector3(73.0f, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Respawns > 0 || bot.Position.x >= 84.5f, 0.5f);
        Assert.Greater(bot.Respawns, 0, "The player crossed the bridge pit in 3D.");
    }

    [UnityTest]
    public IEnumerator TheEndRunNeedsTheRightTimingAndTheExitNeedsEveryPage()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(85.0f, 1.05f, 0f), flat: false);
        yield return CrossPatrols(98.0f, Platform("Patrol_RunA"), Platform("Patrol_RunB"));
        Assert.AreEqual(0, bot.Respawns, "A patrolling spike of the end run could not be jumped.");
        Assert.AreEqual(1, bot.Progress.Collected, "The page of the end run was not collected.");

        yield return bot.Place(new Vector3(98.5f, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 3f, () => bot.ExitRefusals > 0);
        Assert.Greater(bot.ExitRefusals, 0, "The exit did not refuse a player with missing pages.");
        for (int i = 0; i < 4; i++) bot.Progress.Collect();
        yield return bot.Place(new Vector3(98.5f, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Progress.IsComplete);
        Assert.IsTrue(bot.Progress.IsComplete, "The exit did not open with every page.");
    }

    [UnityTest]
    public IEnumerator ThePatrolsOfTheEndRunKillAPlayerWhoJustRuns()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(85.0f, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 6f, () => bot.Respawns > 0 || bot.Position.x >= 98f);
        Assert.Greater(bot.Respawns, 0, "The player ran through the end run without meeting a spike.");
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
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 2D was refused at the start.");
        yield return TestLevel.WaitForTransition();
        // Ferry A.
        var ferryA = Platform("Platform_FerryA");
        yield return ReachX(12.9f, "x 12.9", 10f);
        yield return bot.WaitFor(() => ferryA.transform.position.x <= 16.2f, 14f, "ferry A at the near dock");
        yield return ReachX(15.2f, "x 15.2", 2f);
        yield return bot.Walk(Vector2.zero, 9f, () => ferryA.transform.position.x >= 19.9f);
        yield return ReachX(30f, "x 30", 4f);
        Assert.AreEqual(1, bot.Progress.Collected, "Page 1 was not collected on the ferry.");
        // The tower lift.
        var lift = Platform("Lift_Tower");
        yield return ReachX(32.9f, "x 32.9", 4f);
        yield return bot.WaitFor(() => lift.transform.position.y <= 1.0f, 20f, "the lift at the bottom");
        yield return ReachX(34.6f, "x 34.6", 2f);
        yield return bot.Walk(Vector2.zero, 10f, () => lift.transform.position.y >= 5.6f);
        yield return bot.Walk(Vector2.right, 6f, () => bot.Progress.Collected >= 2);
        Assert.AreEqual(2, bot.Progress.Collected, "Page 2 was not collected on the tower.");
        yield return bot.Walk(Vector2.right, 14f, () => bot.Position.x >= 52.9f && bot.Player.IsGrounded);
        // Ferry B, then the wall that is passed through the door in 3D.
        var ferryB = Platform("Platform_FerryB");
        yield return bot.WaitFor(() => ferryB.transform.position.x <= 56.2f, 14f, "ferry B at the near dock");
        yield return ReachX(55.2f, "x 55.2", 2f);
        yield return bot.Walk(Vector2.zero, 9f, () => ferryB.transform.position.x >= 59.9f);
        yield return ReachX(64.5f, "x 64.5", 4f);
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 3D was refused in front of the wall.");
        yield return TestLevel.WaitForTransition();
        yield return bot.Walk(new Vector2(0f, 1f), 3f, () => bot.Position.z >= 1.9f);
        yield return bot.Walk(Vector2.right, 5f, () => bot.Progress.Collected >= 3);
        Assert.AreEqual(3, bot.Progress.Collected, "Page 3 was not collected behind the door.");
        // The bridge with the spike that comes back, in 2D.
        yield return ReachX(72f, "x 72", 4f);
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 2D was refused in front of the bridge.");
        yield return TestLevel.WaitForTransition();
        yield return CrossPatrols(84.5f, Platform("Patrol_Bridge"));
        Assert.AreEqual(0, bot.Respawns, "A spike hit the player on the bridge.");
        Assert.AreEqual(4, bot.Progress.Collected, "Page 4 was not collected over the bridge.");
        // The end run and the exit.
        yield return CrossPatrols(98.0f, Platform("Patrol_RunA"), Platform("Patrol_RunB"));
        Assert.AreEqual(0, bot.Respawns, "A spike of the end run hit the player.");
        yield return bot.Walk(Vector2.right, 5f, () => bot.Progress.IsComplete);
        Assert.AreEqual(0, bot.Respawns, "The player fell or was hit during the run.");
        Assert.AreEqual(5, bot.Progress.Collected);
        Assert.IsTrue(bot.Progress.IsComplete, "The exit did not open at the end of the run.");
    }

    // A raised lift sits on a pillar, so it does not float over the pit. The pillar hangs from the underside of the lift and its bottom stays
    // at the bottom of the pit, which is the height of the death zone below the level.
    [UnityTest]
    public IEnumerator TheTowerLiftHasAPillarThatStretchesWithItAndStaysAtTheBottomOfThePit()
    {
        yield return bot.Load(Scene);
        var lift = Platform("Lift_Tower");
        var column = lift.transform.Find("Column");
        Assert.IsNotNull(column, "The tower lift has no pillar.");
        var box = column.GetComponent<BoxCollider>();
        var body = lift.transform.Find("Block").GetComponent<BoxCollider>();
        float lowest = float.MaxValue, highest = float.MinValue;
        float until = Time.time + 14f;
        while (Time.time < until)
        {
            yield return new WaitForFixedUpdate();
            Assert.That(box.bounds.min.y, Is.EqualTo(-3f).Within(0.02f), "The pillar bottom moved.");
            Assert.That(box.bounds.max.y, Is.EqualTo(body.bounds.min.y).Within(0.02f), "The pillar does not reach the underside of the lift.");
            lowest = Mathf.Min(lowest, box.bounds.size.y);
            highest = Mathf.Max(highest, box.bounds.size.y);
        }
        Assert.That(highest - lowest, Is.GreaterThan(4f), "The pillar did not stretch while the lift moved.");
        Assert.That(box.bounds.size.x, Is.EqualTo(body.bounds.size.x - 0.04f).Within(0.01f));
        Assert.That(column.GetComponent<MeshRenderer>().sharedMaterial, Is.EqualTo(lift.transform.Find("Block").GetComponent<MeshRenderer>().sharedMaterial), "The pillar does not use the lift material.");
    }

    // A raised lift is a pillar, so a player cannot walk into the space under it from the dock.
    [UnityTest]
    public IEnumerator ThePlayerCannotWalkUnderTheRaisedTowerLiftIn2D()
    {
        yield return bot.Load(Scene);
        var lift = Platform("Lift_Tower");
        yield return bot.WaitFor(() => lift.transform.position.y >= 4.5f, 20f, "the lift raised");
        yield return bot.Place(new Vector3(32.2f, 1.05f, 0f), flat: true);
        yield return bot.Walk(Vector2.right, 1.2f);
        Assert.That(lift.transform.position.y, Is.GreaterThan(2f), "The lift was not raised during the walk.");
        Assert.That(bot.Position.x, Is.LessThan(34f), "The player walked under the raised lift.");
        Assert.AreEqual(0, bot.Respawns);
    }
}
