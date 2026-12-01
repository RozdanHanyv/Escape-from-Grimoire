using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Checks of the Level1 scene that the other levels have in their own test files.
public class LevelOneTests
{
    const string Scene = "Level1";

    LevelBot bot;

    [SetUp]
    public void SetUp() => bot = new LevelBot();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return bot.Unload();
    }

    [UnityTest]
    public IEnumerator TheFinishIsDrawnSoThePlayerCanSeeIt()
    {
        yield return bot.Load(Scene);
        var finish = Object.FindAnyObjectByType<ExitPortal>();
        Assert.IsNotNull(finish);
        var renderer = finish.GetComponentInChildren<MeshRenderer>();
        Assert.IsNotNull(renderer, "The finish has nothing to see.");
        Assert.IsTrue(renderer.enabled);
        Assert.IsNull(renderer.GetComponent<Collider>(), "The drawing of the finish must not block the player.");
        // Only lane 4 (z 3.5 to 4.5) has floor under the finish, so the drawing stays on that lane and does not hang over empty ones.
        Assert.That(renderer.bounds.min.z, Is.GreaterThanOrEqualTo(3.4f), "The finish hangs over the lanes in front of the beam.");
        Assert.That(renderer.bounds.max.z, Is.LessThanOrEqualTo(4.6f), "The finish hangs over the lanes behind the beam.");
    }

    [UnityTest]
    public IEnumerator TheEarlyCheckpointIsBeforeTheBridgeAndEveryCheckpointStandsOnSolidGround()
    {
        yield return bot.Load(Scene);
        var checkpoints = Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude);
        Assert.AreEqual(4, checkpoints.Length);
        var xs = new System.Collections.Generic.List<float>();
        foreach (var checkpoint in checkpoints) xs.Add(checkpoint.SpawnPosition.x);
        xs.Sort();
        Assert.That(xs[0], Is.LessThan(30f), "There is no checkpoint before the lane 8 bridge.");
        foreach (var checkpoint in checkpoints)
        {
            var spawn = checkpoint.SpawnPosition;
            Assert.IsTrue(Physics.Raycast(spawn + Vector3.up * 0.5f, Vector3.down, out var hit, 1f), "A checkpoint spawns above nothing at " + spawn);
            Assert.That(hit.point.y, Is.EqualTo(spawn.y).Within(0.1f), "A checkpoint spawns off the ground at " + spawn);
            Assert.IsFalse(Physics.Raycast(spawn + Vector3.up * 0.1f, Vector3.up, 2.4f, ~0, QueryTriggerInteraction.Ignore), "A checkpoint spawns under a block at " + spawn);
        }
    }

    [UnityTest]
    public IEnumerator AFallFromTheBridgeReturnsThePlayerToTheEarlyCheckpoint()
    {
        yield return bot.Load(Scene);
        yield return bot.Place(new Vector3(24.5f, 2.05f, 3f), flat: false);
        yield return new WaitForSeconds(0.3f);
        // Drop the player into the death zone below the level, as a fall off the bridge does.
        bot.Player.Teleport(new Vector3(31f, -6.5f, 8f));
        yield return bot.WaitFor(() => bot.Respawns > 0, 3f, "a respawn after the fall");
        Assert.That(bot.Position.x, Is.EqualTo(24.5f).Within(0.5f), "The player did not return to the early checkpoint.");
        Assert.That(bot.Position.y, Is.GreaterThan(1.8f));
    }
}
