using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Plays the sections of Level2 one by one. Each puzzle has a test for the view that solves it and, where a wrong view could
// also work by accident, a test that it does not. The sections start from a teleport, so a failure points at one puzzle.
public class LevelTwoTests
{
    const string Scene = "Level2";
    static readonly float[] Hazards = { 85.5f, 88.5f, 92.5f };

    LevelBot bot;

    [SetUp]
    public void SetUp() => bot = new LevelBot();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return bot.Unload();
    }

    [UnityTest]
    public IEnumerator TheLevelHasFivePagesAFinishAndFourCheckpoints()
    {
        yield return bot.Load(Scene);
        Assert.AreEqual(5, Object.FindObjectsByType<PagePickup>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(5, bot.Progress.Total, "The exit counts a different number of pages.");
        Assert.AreEqual(1, Object.FindObjectsByType<ExitPortal>(FindObjectsInactive.Exclude).Length);
        Assert.AreEqual(4, Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude).Length);
    }

    [UnityTest]
    public IEnumerator TheLaneWallStopsThePlayerIn2D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(8.5f, 1.05f, 0f), flat: true);
        yield return bot.Walk(Vector2.right, 4f, null, 0.5f);
        Assert.That(bot.Position.x, Is.LessThan(12f), "The player passed the 3 block wall in the 2D view.");
        Assert.AreEqual(0, bot.Progress.Collected);
    }

    [UnityTest]
    public IEnumerator TheLaneWallCanBeWalkedAroundIn3DToThePageBehindIt()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(8.5f, 1.05f, 0f), flat: false);
        yield return bot.Walk(new Vector2(0f, 1f), 3f, () => bot.Position.z >= 3.9f);
        yield return bot.Walk(Vector2.right, 6f, () => bot.Progress.Collected >= 1, 0.7f);
        Assert.AreEqual(1, bot.Progress.Collected, "The page behind the wall was not reached through the open lane.");
    }

    [UnityTest]
    public IEnumerator ThePitIsCrossedOnTheBridgeOf2DAndTheBridgeIsGoneIn3D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(16.5f, 1.05f, 4f), flat: true);
        yield return bot.Walk(Vector2.right, 8f, () => bot.Position.x >= 29f || bot.Position.y < -1f);
        Assert.AreEqual(0, bot.Respawns, "The player fell in the pit in the 2D view.");
        Assert.AreEqual(1, bot.Progress.Collected, "The page after the pit was not collected.");

        yield return bot.Place(new Vector3(16.5f, 1.05f, 4f), flat: false);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Respawns > 0 || bot.Position.y < -1f);
        Assert.That(bot.Respawns > 0 || bot.Position.y < -1f, "The bridge was solid in the 3D view.");
    }

    [UnityTest]
    public IEnumerator ThePedestalLiftsThePlayerToTheFirstHighPageIn3D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(30f, 1.05f, 4f), flat: false);
        yield return bot.UsePedestal(34.5f, 2f);
        Assert.AreEqual(1, bot.Progress.Collected, "The page above the pedestal was not collected.");
    }

    [UnityTest]
    public IEnumerator ThePedestalDoesNotExistIn2D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(31f, 1.05f, 2f), flat: true);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Position.x >= 38f, 0.5f);
        Assert.That(bot.Position.x, Is.GreaterThan(36f), "The player did not walk past the first pedestal.");
        Assert.AreEqual(0, bot.Progress.Collected, "The page above the first pedestal was collected in 2D.");
        Assert.That(bot.MaxY, Is.LessThan(3.5f), "The player stood on the first pedestal in 2D.");
    }

    [UnityTest]
    public IEnumerator TheStairIsClimbedIn2DToTheTopPage()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(46.5f, 1.05f, 2f), flat: true);
        yield return bot.Walk(Vector2.right, 10f, () => bot.Progress.Collected >= 1, 0.45f);
        Assert.AreEqual(1, bot.Progress.Collected, "The page on top of the stair was not collected in 2D.");
        Assert.That(bot.MaxY, Is.GreaterThan(5.5f), "The player did not climb the stair.");
    }

    [UnityTest]
    public IEnumerator TheStairCannotBeClimbedIn3DBecauseItsStepsAreFarApart()
    {
        yield return bot.Load(Scene);
        // Stand on the top of the first step and head for the second one, which is four lanes away.
        yield return bot.Place(new Vector3(50.5f, 2.05f, 0f), flat: false);
        yield return bot.Walk(new Vector2(0.25f, 1f), 3f, null, 0.5f);
        Assert.AreEqual(0, bot.Progress.Collected);
        Assert.That(bot.Position.y, Is.LessThan(2.5f), "The second step of the stair was reached in 3D.");
    }

    [UnityTest]
    public IEnumerator TheSpikeFieldIsCrossedOnTheBridgeOf2D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(62.5f, 1.05f, 2f), flat: true);
        // Jump onto the one block high bridge at its start, then walk over the spikes.
        yield return bot.Walk(Vector2.right, 1f, () => bot.Position.x >= 63.8f);
        yield return bot.Walk(Vector2.right, 1f, () => bot.Position.y > 1.9f, 0.3f);
        yield return bot.Walk(Vector2.right, 12f, () => bot.Position.x >= 76f);
        Assert.AreEqual(0, bot.Respawns, "A spike was touched on the bridge.");
        Assert.That(bot.Position.x, Is.GreaterThanOrEqualTo(76f));
    }

    [UnityTest]
    public IEnumerator TheSpikeFieldCannotBeCrossedIn3DInItsLane()
    {
        yield return bot.Load(Scene);
        // The spikes stand in lane 0 and kill in 3D only there, so the player walks in that lane. Another lane walks past them, see HazardLaneTests.
        yield return bot.Place(new Vector3(62.5f, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 6f, () => bot.Respawns > 0 || bot.Position.x > 75f, 0.55f);
        Assert.Greater(bot.Respawns, 0, "The player crossed 7 spikes by jumping.");
    }

    [UnityTest]
    public IEnumerator TheSecondPedestalLiftsThePlayerToTheLastPageIn3D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(77f, 1.05f, 4f), flat: false);
        yield return bot.UsePedestal(80.5f, 2f);
        Assert.AreEqual(1, bot.Progress.Collected, "The page above the second pedestal was not collected.");
    }

    [UnityTest]
    public IEnumerator TheSecondPedestalDoesNotExistIn2D()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(77.5f, 1.05f, 2f), flat: true);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Position.x >= 83.5f, 0.5f);
        Assert.That(bot.Position.x, Is.GreaterThan(82f), "The player did not walk past the second pedestal.");
        Assert.AreEqual(0, bot.Progress.Collected, "The page above the second pedestal was collected in 2D.");
        Assert.That(bot.MaxY, Is.LessThan(3.5f), "The player stood on the second pedestal in 2D.");
    }

    [UnityTest]
    public IEnumerator TheHazardsBeforeTheExitCanBeJumpedOverAndTheExitNeedsEveryPage()
    {
        yield return bot.Load(Scene);
        // With a page missing the exit refuses, even for a player that got through the hazards.
        yield return bot.Place(new Vector3(83f, 1.05f, 0f), flat: false);
        yield return bot.WalkOverHazards(Hazards, 10f, () => bot.Position.x >= 94.5f || bot.Respawns > 0);
        Assert.AreEqual(0, bot.Respawns, "A hazard before the exit could not be jumped over.");
        yield return bot.Walk(Vector2.right, 2f, () => bot.ExitRefusals > 0);
        Assert.Greater(bot.ExitRefusals, 0, "The exit did not refuse the player who has no page.");
        Assert.IsFalse(bot.Progress.IsComplete);

        for (int i = 0; i < 5; i++) bot.Progress.Collect();
        yield return bot.Place(new Vector3(93.8f, 1.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 4f, () => bot.Progress.IsComplete);
        Assert.IsTrue(bot.Progress.IsComplete, "The exit did not open with every page.");
    }
}
