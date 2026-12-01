using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Plays the real LevelTest scene, so a change of its blocks or gates that makes a page unreachable fails here and not in a playtest.
public class LevelTestSceneTests
{
    PlayerController player;
    DimensionManager manager;
    Scene scene;

    [SetUp]
    public void SetUp()
    {
        // The jump of the player depends on the frame time, so keep the longest frame short.
        Time.maximumDeltaTime = 0.02f;
    }

    // The scene is loaded on top of the test scene and unloaded again, so its player, manager and pages do not reach the next test.
    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Time.maximumDeltaTime = 1f / 3f;
        Time.timeScale = 1f;
        if (scene.IsValid() && scene.isLoaded)
        {
            var unload = SceneManager.UnloadSceneAsync(scene);
            while (unload != null && !unload.isDone) yield return null;
        }
    }

    // The Checkpoint prefab marks the spot with a lilac, which every level that uses the prefab shows.
    [UnityTest]
    public IEnumerator TheCheckpointPrefabShowsALilacWithNoCollider()
    {
        yield return Load();
        var checkpoint = Object.FindAnyObjectByType<Checkpoint>();
        Assert.IsNotNull(checkpoint, "LevelTest has no checkpoint.");
        var lilac = checkpoint.transform.Find("Lilac");
        Assert.IsNotNull(lilac, "The checkpoint has no lilac.");
        Assert.IsNull(checkpoint.transform.Find("Flag"), "The checkpoint still has the flag.");
        Assert.IsNotEmpty(lilac.GetComponentsInChildren<MeshRenderer>(), "The lilac draws nothing.");
        Assert.IsEmpty(lilac.GetComponentsInChildren<Collider>(true), "The lilac has a collider and would block the player.");
    }

    IEnumerator Load()
    {
        var load = SceneManager.LoadSceneAsync("LevelTest", LoadSceneMode.Additive);
        while (!load.isDone) yield return null;
        scene = SceneManager.GetSceneByName("LevelTest");
        yield return null;
        player = Object.FindAnyObjectByType<PlayerController>();
        manager = Object.FindAnyObjectByType<DimensionManager>();
        Assert.IsNotNull(player, "LevelTest has no player.");
        Assert.IsNotNull(manager, "LevelTest has no DimensionManager.");
        player.useDebugInput = true;
        // Stand on the floor in front of the step to the column. Page 2 sits above the column.
        player.Teleport(new Vector3(8f, 1.05f, 0f));
        yield return new WaitForSeconds(0.4f);
    }

    // Walks right and jumps every half second until the time runs out or a page was collected.
    IEnumerator WalkAndJump(float seconds)
    {
        float until = Time.time + seconds;
        float nextJump = Time.time;
        player.debugMove = Vector2.right;
        while (Time.time < until && LevelProgress.Instance.Collected == 0)
        {
            if (Time.time >= nextJump)
            {
                player.debugJump = true;
                nextJump = Time.time + 0.45f;
            }
            yield return null;
        }
        player.debugMove = Vector2.zero;
    }

    [UnityTest]
    public IEnumerator PageTwoIsNotReachableInTheThreeDView()
    {
        yield return Load();
        yield return WalkAndJump(5f);
        Assert.AreEqual(0, LevelProgress.Instance.Collected, "Page 2 was collected without the 2D stair.");
    }

    [UnityTest]
    public IEnumerator PageTwoCanBeReachedInTheTwoDViewByClimbingTheGate()
    {
        yield return Load();
        Assert.IsTrue(manager.Toggle(), "The switch to 2D was refused at the foot of the stair.");
        yield return TestLevel.WaitForTransition();
        yield return WalkAndJump(6f);
        Assert.AreEqual(1, LevelProgress.Instance.Collected, "The player could not climb the gate and the column to Page 2.");
    }
}
