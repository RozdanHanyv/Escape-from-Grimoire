using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class RespawnTests
{
    // The player stands on the floor, whose top is at y = 1.
    const float FloorTop = 1f;
    static readonly Vector3 Spawn = new Vector3(1.5f, FloorTop + 0.02f, 0.5f);

    TestLevel level;
    PlayerRespawn respawn;
    GameObject checkpointObject;

    [SetUp]
    public void SetUp() => level = new TestLevel();

    [TearDown]
    public void TearDown()
    {
        if (checkpointObject != null) Object.DestroyImmediate(checkpointObject);
        level.Destroy();
    }

    // The respawn component reads the position of the player in Awake, so the player must already stand at its start.
    void StartLevel(int floorEnd)
    {
        level.Floor(0, floorEnd);
        level.Start(Spawn);
        respawn = level.Player.gameObject.AddComponent<PlayerRespawn>();
    }

    // A trigger on the Default layer, as the Checkpoint tooltip asks, with the spawn point at the position of the object.
    void AddCheckpoint(Vector3 spawnPosition)
    {
        checkpointObject = new GameObject("Checkpoint") { layer = 0 };
        checkpointObject.transform.position = spawnPosition;
        var box = checkpointObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(1f, 3f, 3f);
        box.center = new Vector3(0f, 1f, 0f);
        checkpointObject.AddComponent<Checkpoint>();
    }

    [UnityTest]
    public IEnumerator FallingPastTheLimitPutsThePlayerBackOnTheStart()
    {
        StartLevel(3);
        yield return level.WaitForGround();

        int raised = 0;
        System.Action<PlayerRespawn> count = _ => raised++;
        PlayerRespawn.Respawned += count;
        try
        {
            // Walk off the right end of the floor, then stop pushing so the player falls straight down.
            level.Player.debugMove = Vector2.right;
            float until = Time.time + 3f;
            while (level.Player.transform.position.x < 5f && Time.time < until) yield return null;
            level.Player.debugMove = Vector2.zero;

            until = Time.time + 4f;
            while (raised == 0 && Time.time < until) yield return null;
        }
        finally
        {
            PlayerRespawn.Respawned -= count;
        }

        Assert.AreEqual(1, raised, "The player did not respawn after the fall.");
        Assert.That(Vector3.Distance(level.Player.transform.position, Spawn), Is.LessThan(0.5f), "The player did not return to the start.");
    }

    [UnityTest]
    public IEnumerator AReachedCheckpointReplacesTheStart()
    {
        StartLevel(9);
        var checkpointSpawn = new Vector3(6.5f, FloorTop + 0.02f, 0.5f);
        AddCheckpoint(checkpointSpawn);
        yield return level.WaitForGround();

        level.Player.debugMove = Vector2.right;
        float until = Time.time + 4f;
        while (level.Player.transform.position.x < 7.5f && Time.time < until) yield return null;
        level.Player.debugMove = Vector2.zero;
        Assert.That(level.Player.transform.position.x, Is.GreaterThan(7f), "The player did not walk past the checkpoint.");

        respawn.Respawn();
        Assert.That(Vector3.Distance(level.Player.transform.position, checkpointSpawn), Is.LessThan(0.01f), "The respawn did not use the checkpoint.");
    }

    [UnityTest]
    public IEnumerator ARespawnClearsTheSpeed()
    {
        StartLevel(9);
        yield return level.WaitForGround();

        level.Player.debugJump = true;
        yield return new WaitForSeconds(0.15f);
        Assert.Greater(level.Player.Velocity.y, 1f, "The player should still be rising.");

        respawn.Respawn();
        Assert.That(level.Player.Velocity.magnitude, Is.LessThan(0.01f), "The respawn kept the old speed.");
    }

    [UnityTest]
    public IEnumerator TheCameraJumpsToThePlayerAfterARespawn()
    {
        StartLevel(9);
        var cameraObject = new GameObject("Camera");
        try
        {
            cameraObject.AddComponent<Camera>();
            var follow = cameraObject.AddComponent<DimensionCamera>();
            follow.Target = level.Player.transform;
            yield return level.WaitForGround();

            level.Player.debugMove = Vector2.right;
            float until = Time.time + 4f;
            while (level.Player.transform.position.x < 7f && Time.time < until) yield return null;
            level.Player.debugMove = Vector2.zero;
            Assert.That(cameraObject.transform.position.x, Is.GreaterThan(Spawn.x + 2f), "The camera should be following the player to the right.");

            // The camera smooths its follow movement, so only a snap puts it back at once.
            respawn.Respawn();
            Assert.That(cameraObject.transform.position.x, Is.EqualTo(Spawn.x).Within(0.01f), "The camera did not snap to the respawned player.");
        }
        finally
        {
            Object.DestroyImmediate(cameraObject);
        }
    }

    [UnityTest]
    public IEnumerator ARespawnInThe2DViewKeepsThePlayerOnTheNewDepth()
    {
        StartLevel(9);
        yield return level.WaitForGround();
        level.Manager.SetMode(DimensionMode.Mode2D);
        yield return TestLevel.WaitForTransition();

        // The checkpoint sits on another Z layer than the one the player was locked to.
        var farSpawn = new Vector3(5.5f, FloorTop + 0.02f, 2.5f);
        respawn.SetCheckpoint(farSpawn);
        respawn.Respawn();
        yield return new WaitForSeconds(0.3f);

        Assert.That(level.Player.transform.position.z, Is.EqualTo(2.5f).Within(0.01f), "The Z lock pulled the player back to the old depth.");
        Assert.That(level.Player.transform.position.y, Is.InRange(FloorTop, FloorTop + 0.1f), "The player did not stand on the floor after the respawn.");
    }
}
