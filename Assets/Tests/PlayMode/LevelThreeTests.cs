using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Plays the sections of Level3, the level of moving platforms and hazards. The platforms move on their own, so each test first
// waits until the platform it needs is at the end where the player boards it.
public class LevelThreeTests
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
    public IEnumerator TheLevelHasFivePagesAFinishFiveCheckpointsAndFourMovingPlatforms()
    {
        yield return bot.Load(Scene);
        Assert.AreEqual(5, Object.FindObjectsByType<PagePickup>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(5, bot.Progress.Total);
        Assert.AreEqual(1, Object.FindObjectsByType<ExitPortal>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(5, Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(4, Object.FindObjectsByType<MovingPlatform>(FindObjectsInactive.Exclude).Length);
    }

    IEnumerator RideThePitPlatform(bool flat)
    {
        yield return bot.Load(Scene);
        var platform = Platform("Platform_Pit");
        yield return bot.Place(new Vector3(21.3f, 1.05f, 2f), flat);
        yield return bot.WaitFor(() => platform.transform.position.x <= 23.2f, 14f, "the pit platform at its left end");
        // The platform is as high as the floor, so the player walks on without a jump, and then stands still.
        // The page hangs above the middle of the pit at the head height of a player on the platform.
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.x >= 22.5f && bot.Player.IsGrounded);
        yield return bot.Walk(Vector2.zero, 9f, () => bot.Position.x >= 32.5f);
        Assert.AreEqual(0, bot.Respawns, "The player fell off the platform.");
        Assert.AreEqual(1, bot.Progress.Collected, "The page above the pit was not collected from the platform.");
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= 35.5f);
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(35f), "The player did not get off the platform on the far side.");
    }

    [UnityTest]
    public IEnumerator ThePitPlatformCarriesThePlayerAcrossIn3D() => RideThePitPlatform(false);

    [UnityTest]
    public IEnumerator ThePitPlatformCarriesThePlayerAcrossIn2D() => RideThePitPlatform(true);

    [UnityTest]
    public IEnumerator ThePitCannotBeJumpedWithoutThePlatform()
    {
        yield return bot.Load(Scene);
        var platform = Platform("Platform_Pit");
        yield return bot.Place(new Vector3(20.8f, 1.05f, 2f), flat: false);
        yield return bot.WaitFor(() => platform.transform.position.x >= 29f, 14f, "the pit platform in the middle");
        yield return bot.Walk(Vector2.right, 4f, () => bot.Respawns > 0 || bot.Position.x > 34.5f, 0.45f);
        Assert.Greater(bot.Respawns, 0, "The player crossed the 12 block pit by jumping.");
    }

    IEnumerator RideTheTowerLift(bool flat)
    {
        yield return bot.Load(Scene);
        var lift = Platform("Lift_Tower");
        yield return bot.Place(new Vector3(37.6f, 1.05f, 2f), flat);
        yield return bot.WaitFor(() => lift.transform.position.y <= 1.3f, 16f, "the tower lift at the bottom");
        // The lift starts half a block above the floor, so boarding needs a jump.
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.x >= 38.4f);
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.y > 1.4f && bot.Player.IsGrounded, 0.4f);
        Assert.Greater(bot.Position.y, 1.4f, "The player did not get on the tower lift.");
        yield return bot.Walk(Vector2.zero, 8f, () => lift.transform.position.y >= 7.7f);
        Assert.Greater(bot.Position.y, 7.7f, "The lift did not carry the player up.");
        yield return bot.Walk(Vector2.right, 4f, () => bot.Progress.Collected >= 1);
        Assert.AreEqual(1, bot.Progress.Collected, "The page on the high ledge was not collected.");
    }

    [UnityTest]
    public IEnumerator TheTowerLiftCarriesThePlayerToTheHighLedgeIn3D() => RideTheTowerLift(false);

    [UnityTest]
    public IEnumerator TheTowerLiftCarriesThePlayerToTheHighLedgeIn2D() => RideTheTowerLift(true);

    // A raised lift is a pillar that reaches the floor, so the space under it cannot be entered from the side.
    IEnumerator WalkAtARaisedLift(string liftName, float startX, float stopBefore, bool flat)
    {
        yield return bot.Load(Scene);
        var lift = Platform(liftName);
        float top = lift.transform.position.y + (liftName == "Lift_Tower" ? 6.5f : 4.5f);
        yield return bot.WaitFor(() => lift.transform.position.y >= top - 0.8f, 20f, "the lift raised");
        yield return bot.Place(new Vector3(startX, 1.05f, 2f), flat);
        // The lift stays above the player for several seconds at the top and then comes down, so walk at it for a short time.
        yield return bot.Walk(Vector2.right, 1.2f);
        Assert.That(lift.transform.position.y, Is.GreaterThan(3f), "The lift was not raised during the walk.");
        Assert.That(bot.Position.x, Is.LessThan(stopBefore), "The player walked under the raised lift.");
        Assert.AreEqual(0, bot.Respawns);
    }

    // The pillar under a lift stretches with the lift, and its bottom stays inside the floor (the floor top is y 1), so no stub shows below the level.
    IEnumerator CheckTheLiftPillar(string liftName)
    {
        yield return bot.Load(Scene);
        var lift = Platform(liftName);
        var column = lift.transform.Find("Column");
        Assert.IsNotNull(column, liftName + " has no pillar.");
        var box = column.GetComponent<BoxCollider>();
        var body = lift.transform.Find("Block").GetComponent<BoxCollider>();
        float lowest = float.MaxValue, highest = float.MinValue;
        float until = Time.time + 12f;
        while (Time.time < until)
        {
            yield return new WaitForFixedUpdate();
            Assert.That(box.bounds.min.y, Is.EqualTo(0.5f).Within(0.02f), "The pillar bottom moved.");
            Assert.That(box.bounds.max.y, Is.EqualTo(body.bounds.min.y).Within(0.02f), "The pillar does not reach the underside of the lift.");
            lowest = Mathf.Min(lowest, box.bounds.size.y);
            highest = Mathf.Max(highest, box.bounds.size.y);
        }
        Assert.That(highest - lowest, Is.GreaterThan(2f), "The pillar did not stretch while the lift moved.");
        // The pillar is a little smaller than the lift on every side, so the part that sits in the floor does not share a face with the floor and flicker.
        Assert.That(box.bounds.size.x, Is.EqualTo(body.bounds.size.x - 0.04f).Within(0.01f), "The pillar is not just inside the lift on the sides.");
        Assert.That(box.bounds.min.z, Is.GreaterThan(body.bounds.min.z + 0.01f), "The front of the pillar shares a plane with the front of the floor.");
        Assert.That(box.bounds.max.z, Is.LessThan(body.bounds.max.z - 0.01f), "The back of the pillar shares a plane with the back of the floor.");
        Assert.That(column.GetComponent<MeshRenderer>().sharedMaterial, Is.EqualTo(lift.transform.Find("Block").GetComponent<MeshRenderer>().sharedMaterial), "The pillar does not use the lift material.");
    }

    [UnityTest]
    public IEnumerator TheTowerLiftPillarKeepsItsBottomInsideTheFloorAndItsTopAtTheLift() => CheckTheLiftPillar("Lift_Tower");

    [UnityTest]
    public IEnumerator TheBridgeLiftPillarKeepsItsBottomInsideTheFloorAndItsTopAtTheLift() => CheckTheLiftPillar("Lift_Bridge");

    [UnityTest]
    public IEnumerator ThePlayerCannotWalkUnderTheRaisedTowerLiftIn3D() => WalkAtARaisedLift("Lift_Tower", 37f, 39.0f, false);

    [UnityTest]
    public IEnumerator ThePlayerCannotWalkUnderTheRaisedTowerLiftIn2D() => WalkAtARaisedLift("Lift_Tower", 37f, 39.0f, true);

    [UnityTest]
    public IEnumerator ThePlayerCannotWalkUnderTheRaisedBridgeLift() => WalkAtARaisedLift("Lift_Bridge", 63.4f, 66.0f, false);

    [UnityTest]
    public IEnumerator ThePlatformOverTheSpikesCarriesThePlayerAndGivesThePage()
    {
        yield return bot.Load(Scene);
        var platform = Platform("Platform_Spikes");
        // The jump of the player rises about 1.1 blocks, so the step up from the floor (top at y 1) must leave a margin.
        float step = platform.GetComponentInChildren<Collider>().bounds.max.y - 1f;
        Assert.LessOrEqual(step, 0.8f, "The spike platform is too high to board with a comfortable jump.");
        yield return bot.Place(new Vector3(49.6f, 1.05f, 2f), flat: false);
        yield return bot.WaitFor(() => platform.transform.position.x <= 52.2f, 14f, "the spike platform at its left end");
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.y > 1.6f && bot.Player.IsGrounded, 0.4f);
        Assert.Greater(bot.Position.y, 1.6f, "The player did not get on the platform.");
        yield return bot.Walk(Vector2.zero, 9f, () => bot.Position.x >= 59.2f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "A spike was touched while riding.");
        Assert.AreEqual(1, bot.Progress.Collected, "The page above the spikes was not collected.");
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= 62f);
        Assert.AreEqual(0, bot.Respawns, "A spike was touched when getting off.");
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(61f));
    }

    // The seven spikes stand in all five lanes, so a player cannot step to another lane and walk past them in 3D.
    [UnityTest]
    public IEnumerator TheSpikeFieldFillsEveryLane()
    {
        yield return bot.Load(Scene);
        var count = new int[5];
        foreach (var zone in Object.FindObjectsByType<DeathZone>(FindObjectsInactive.Exclude))
        {
            var p = zone.transform.position;
            if (p.x > 52f && p.x < 59f && zone.GetComponent<BoxCollider>().size.y < 0.6f) count[Mathf.RoundToInt(p.z)]++;
        }
        for (int lane = 0; lane < 5; lane++) Assert.AreEqual(7, count[lane], "The spike field has the wrong number of spikes in lane " + lane + ".");
    }

    [UnityTest]
    public IEnumerator TheSpikesCannotBeJumpedOverWithoutThePlatformInTheFirstAndTheLastLane()
    {
        yield return bot.Load(Scene);
        var platform = Platform("Platform_Spikes");
        foreach (float lane in new[] { 0f, 4f })
        {
            yield return bot.Place(new Vector3(49.6f, 1.05f, lane), flat: false);
            yield return bot.WaitFor(() => platform.transform.position.x >= 57.5f, 14f, "the spike platform at its right end");
            yield return bot.Walk(Vector2.right, 4f, () => bot.Respawns > 0 || bot.Position.x > 62f, 0.55f);
            Assert.Greater(bot.Respawns, 0, "The player crossed the spike field on foot in lane " + lane + ".");
        }
    }

    IEnumerator ReachTowerA()
    {
        var lift = Platform("Lift_Bridge");
        yield return bot.Place(new Vector3(64.4f, 1.05f, 2f), flat: false);
        yield return bot.WaitFor(() => lift.transform.position.y <= 1.3f, 16f, "the bridge lift at the bottom");
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.x >= 65.4f);
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.y > 1.4f && bot.Player.IsGrounded, 0.4f);
        Assert.Greater(bot.Position.y, 1.4f, "The player did not get on the bridge lift.");
        yield return bot.Walk(Vector2.zero, 8f, () => lift.transform.position.y >= 5.7f);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= 69.3f);
        Assert.Greater(bot.Position.y, 5.9f, "The lift did not bring the player on top of the first tower.");
    }

    [UnityTest]
    public IEnumerator TheBridgeBetweenTheTowersIsWalkedIn2D()
    {
        yield return bot.Load(Scene);
        yield return ReachTowerA();
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 2D was refused on the tower.");
        yield return TestLevel.WaitForTransition();
        yield return bot.Walk(Vector2.right, 8f, () => bot.Progress.Collected >= 1 || bot.Position.y < 4f);
        Assert.AreEqual(1, bot.Progress.Collected, "The page on the second tower was not collected.");
        Assert.AreEqual(0, bot.Respawns);
    }

    [UnityTest]
    public IEnumerator TheGapBetweenTheTowersCannotBeJumpedIn3D()
    {
        yield return bot.Load(Scene);
        yield return ReachTowerA();
        yield return bot.Walk(Vector2.right, 5f, () => bot.Position.x >= 78f || bot.Position.y < 3f, 0.5f);
        Assert.AreEqual(0, bot.Progress.Collected, "The second tower was reached in 3D.");
        Assert.That(bot.Position.x, Is.LessThan(77.5f), "The player crossed the 8 block gap by jumping.");
    }

    [UnityTest]
    public IEnumerator TheHazardRunLeadsToThePedestalAndTheExitNeedsEveryPage()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(87.5f, 1.05f, 0f), flat: false);
        yield return bot.WalkOverHazards(new[] { 90.5f, 94.5f, 98.5f }, 10f, () => bot.Position.x >= 100f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "A hazard of the run could not be jumped over.");
        yield return bot.UsePedestal(102.5f, 2f);
        Assert.AreEqual(1, bot.Progress.Collected, "The page above the pedestal was not collected.");

        yield return bot.Place(new Vector3(105.5f, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 3f, () => bot.ExitRefusals > 0);
        Assert.Greater(bot.ExitRefusals, 0, "The exit did not refuse a player with missing pages.");
        for (int i = 0; i < 4; i++) bot.Progress.Collect();
        yield return bot.Place(new Vector3(105.5f, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Progress.IsComplete);
        Assert.IsTrue(bot.Progress.IsComplete, "The exit did not open with every page.");
    }

    // Plays the whole level from the start to the exit in one go, so a seam between two sections cannot be broken without a test failing.
    // The section tests start each section from a teleport, and this run shows that one section leads to the next.
    [UnityTest, Category("WholeLevel")]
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
        // The player waits at the foot of the tower lift, as the section test does, so the lift cannot leave before the boarding jump.
        yield return bot.ReachX(37.6f, "foot of the tower lift", 6f);
        var tower = Platform("Lift_Tower");
        yield return bot.WaitFor(() => tower.transform.position.y <= 1.3f, 16f, "the tower lift at the bottom");
        yield return bot.ReachX(38.4f, "tower lift", 3f);
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.y > 1.4f && bot.Player.IsGrounded, 0.4f);
        Assert.Greater(bot.Position.y, 1.4f, "The player did not get on the tower lift.");
        yield return bot.Walk(Vector2.zero, 8f, () => tower.transform.position.y >= 7.7f);
        Assert.Greater(bot.Position.y, 7.7f, "The lift did not carry the player up.");
        yield return bot.Walk(Vector2.right, 6f, () => bot.Progress.Collected >= 2);
        Assert.AreEqual(2, bot.Progress.Collected, "Page 2 was not collected on the high ledge.");
        // The ledge ends and the player drops to the floor, waits to land, and goes on to the spike platform.
        yield return bot.ReachX(49.6f, "spike platform dock", 20f);
        yield return bot.WaitFor(() => bot.Player.IsGrounded, 4f, "the landing at the spike platform dock");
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
        yield return bot.ReachX(64.4f, "foot of the bridge lift", 3f);
        yield return bot.WaitFor(() => bridge.transform.position.y <= 1.3f, 16f, "the bridge lift at the bottom");
        yield return bot.ReachX(65.4f, "bridge lift", 2f);
        yield return bot.Walk(Vector2.right, 2f, () => bot.Position.y > 1.4f && bot.Player.IsGrounded, 0.4f);
        Assert.Greater(bot.Position.y, 1.4f, "The player did not get on the bridge lift.");
        yield return bot.Walk(Vector2.zero, 8f, () => bridge.transform.position.y >= 5.7f);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= 69.3f);
        Assert.Greater(bot.Position.y, 5.9f, "The lift did not bring the player on top of the first tower.");
        Assert.IsTrue(bot.Manager.Toggle(), "The switch to 2D was refused on the tower.");
        yield return TestLevel.WaitForTransition();
        yield return bot.Walk(Vector2.right, 8f, () => bot.Progress.Collected >= 4 || bot.Position.y < 4f);
        Assert.AreEqual(4, bot.Progress.Collected, "Page 4 was not collected on the second tower.");
        // The hazard run is jumped in 2D, and then the pedestal is climbed in 3D for page 5.
        yield return bot.ReachX(87.5f, "hazard run", 14f);
        yield return bot.WalkOverHazards(new[] { 90.5f, 94.5f, 98.5f }, 12f, () => bot.Position.x >= 100f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "A hazard of the run could not be jumped over.");
        yield return bot.WaitFor(() => bot.Player.IsGrounded, 3f, "the landing after the hazard run");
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
