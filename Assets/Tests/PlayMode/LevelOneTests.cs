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

    // The finish carries the crayon swirl that the team drew, and not a flat color.
    [UnityTest]
    public IEnumerator TheFinishShowsTheCrayonSwirl()
    {
        yield return bot.Load(Scene);
        var renderer = Object.FindAnyObjectByType<ExitPortal>().GetComponentInChildren<MeshRenderer>();
        var texture = renderer.sharedMaterial.mainTexture;
        Assert.IsNotNull(texture, "The finish has no texture.");
        Assert.AreEqual("PortalSwirl", texture.name);
        Assert.AreEqual(Color.white, renderer.sharedMaterial.color, "The tint of the finish changes the colors of the drawing.");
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

    static int World3D => LayerMask.GetMask("World3D");

    // The block whose cell is (x, y) in lane z, found by its collider. A lane z covers z - 0.5 to z + 0.5.
    static Collider BlockAt(int x, int y, int z)
    {
        var hits = Physics.OverlapBox(new Vector3(x + 0.5f, y + 0.5f, z), Vector3.one * 0.4f, Quaternion.identity, World3D, QueryTriggerInteraction.Ignore);
        return hits.Length > 0 ? hits[0] : null;
    }

    // The front lane of each platform, from the x of its first column to the x of its last, and the y of its top.
    static readonly (string name, int fromX, int toX, int lane, int top)[] Platforms =
    {
        ("start", 0, 5, 0, 0), ("checkpoint 0", 22, 27, 3, 1), ("checkpoint 1", 36, 41, 0, 0),
        ("checkpoint 2", 68, 73, 0, 0), ("maze", 80, 104, 0, 7), ("checkpoint 3", 105, 110, 0, 0),
    };

    // The large platforms reach down to y -3, just above the death zone, so they do not look as if they float.
    [UnityTest]
    public IEnumerator TheMazeAndTheCheckpointPlatformsReachDownToTheBottomInTheFrontLane()
    {
        yield return bot.Load(Scene);
        foreach (var p in Platforms)
            for (int x = p.fromX; x <= p.toX; x++)
                for (int y = -3; y < 0; y++)
                    Assert.IsNotNull(BlockAt(x, y, p.lane), $"The {p.name} has no block at x {x}, y {y} in lane {p.lane}.");
    }

    // The stepping stones at x 51, 52 and 55 stay thin, because in 2D their blocks would close the path on the floor at y -3 below them.
    [UnityTest]
    public IEnumerator The2DPathUnderTheSteppingStonesStaysOpen()
    {
        yield return bot.Load(Scene);
        int flat = LayerMask.GetMask("Flat2D");
        for (int x = 49; x <= 55; x++)
            for (int y = -2; y <= -1; y++)
                Assert.IsFalse(Physics.CheckBox(new Vector3(x + 0.5f, y + 0.5f, 0f), Vector3.one * 0.4f, Quaternion.identity, flat, QueryTriggerInteraction.Ignore),
                    $"The 2D collision fills x {x}, y {y}, which is the path under the stepping stones.");
    }

    [UnityTest]
    public IEnumerator TheCheckpointPlatformsHaveAGrassTopOverDirt()
    {
        yield return bot.Load(Scene);
        foreach (var p in Platforms)
        {
            if (p.name == "maze") continue;
            for (int x = p.fromX; x <= p.toX; x++)
            {
                var top = BlockAt(x, p.top, p.lane);
                Assert.IsNotNull(top);
                StringAssert.StartsWith("GrassBlock", top.name, $"The top of the {p.name} at x {x} is not grass.");
                var below = BlockAt(x, p.top - 1, p.lane);
                Assert.IsNotNull(below);
                Assert.That(below.name.StartsWith("Dirt") || below.name.StartsWith("RootedDirt"), $"Below the grass of the {p.name} at x {x} is {below.name}, not dirt.");
            }
        }
    }

    [UnityTest]
    public IEnumerator EveryCheckpointShowsALilacAndNoFlag()
    {
        yield return bot.Load(Scene);
        foreach (var checkpoint in Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude))
        {
            Assert.IsNotNull(checkpoint.transform.Find("Lilac"), checkpoint.name + " has no lilac.");
            Assert.IsNull(checkpoint.transform.Find("Pole"), checkpoint.name + " still has the pole of the flag.");
            Assert.IsNull(checkpoint.transform.Find("Flag"), checkpoint.name + " still has the flag.");
        }
    }

    // A plant is only drawn. A collider would stop the player, and one on World3D would also become a wall in 2D.
    [UnityTest]
    public IEnumerator ThePlantsHaveNoColliderAndAreNotOnTheBlockLayer()
    {
        yield return bot.Load(Scene);
        int plants = 0;
        foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
        {
            var root = renderer.transform.parent;
            if (root == null || !(root.name.StartsWith("ShortGrass") || root.name.StartsWith("Lilac"))) continue;
            plants++;
            Assert.IsEmpty(root.GetComponentsInChildren<Collider>(true), root.name + " has a collider.");
            Assert.AreNotEqual(LayerMask.NameToLayer("World3D"), renderer.gameObject.layer, root.name + " is on the World3D layer.");
        }
        Assert.Greater(plants, 0, "Level1 has no short grass and no lilac.");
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
