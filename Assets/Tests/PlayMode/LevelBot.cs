using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Plays a level scene with the debug input of the player, so a test can walk a puzzle the way a person would.
// It loads the scene on top of the test scene and unloads it again, so no object of the level reaches the next test.
sealed class LevelBot
{
    public PlayerController Player { get; private set; }
    public DimensionManager Manager { get; private set; }
    public LevelProgress Progress => LevelProgress.Instance;
    public int Respawns { get; private set; }
    public int ExitRefusals { get; private set; }
    public float MaxY { get; private set; }

    Scene scene;
    readonly Action<PlayerRespawn> onRespawn;
    readonly Action onExitRefused;

    public LevelBot()
    {
        onRespawn = _ => Respawns++;
        onExitRefused = () => ExitRefusals++;
        // The player moves in FixedUpdate, and this cap limits how many fixed steps one frame may run, so a slow frame cannot skip a long stretch of movement.
        Time.maximumDeltaTime = 0.02f;
    }

    public IEnumerator Load(string sceneName)
    {
        var load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        while (!load.isDone) yield return null;
        scene = SceneManager.GetSceneByName(sceneName);
        yield return null;
        Player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
        Manager = UnityEngine.Object.FindAnyObjectByType<DimensionManager>();
        Player.useDebugInput = true;
        PlayerRespawn.Respawned += onRespawn;
        LevelProgress.ExitRefused += onExitRefused;
    }

    public IEnumerator Unload()
    {
        PlayerRespawn.Respawned -= onRespawn;
        LevelProgress.ExitRefused -= onExitRefused;
        Time.maximumDeltaTime = 1f / 3f;
        Time.timeScale = 1f;
        if (scene.IsValid() && scene.isLoaded)
        {
            var unload = SceneManager.UnloadSceneAsync(scene);
            while (unload != null && !unload.isDone) yield return null;
        }
    }

    public Vector3 Position => Player.transform.position;

    /// <summary>Puts the player at a place in the 3D or the 2D view and waits for the view to settle.</summary>
    public IEnumerator Place(Vector3 position, bool flat)
    {
        Player.debugMove = Vector2.zero;
        if (DimensionManager.Mode == DimensionMode.Mode2D) Manager.SetMode(DimensionMode.Mode3D);
        yield return TestLevel.WaitForTransition();
        Player.Teleport(position);
        if (flat) Manager.SetMode(DimensionMode.Mode2D);
        yield return TestLevel.WaitForTransition();
        Respawns = 0;
        MaxY = 0f;
        yield return new WaitForSeconds(0.3f);
    }

    /// <summary>Walks in one direction, jumping every jumpPeriod seconds when it is above zero, until the time runs out or until returns true.</summary>
    public IEnumerator Walk(Vector2 direction, float seconds, Func<bool> until = null, float jumpPeriod = 0f)
    {
        float end = Time.time + seconds;
        float nextJump = Time.time;
        while (Time.time < end && (until == null || !until()))
        {
            Player.debugMove = direction;
            if (jumpPeriod > 0f && Time.time >= nextJump)
            {
                Player.debugJump = true;
                nextJump = Time.time + jumpPeriod;
            }
            MaxY = Mathf.Max(MaxY, Position.y);
            yield return null;
        }
        Player.debugMove = Vector2.zero;
    }

    /// <summary>Walks right and jumps once before each hazard, at the place from which the jump clears it.</summary>
    public IEnumerator WalkOverHazards(float[] hazardCenters, float seconds, Func<bool> until)
    {
        float end = Time.time + seconds;
        int next = 0;
        while (Time.time < end && !until())
        {
            Player.debugMove = Vector2.right;
            // A jump clears a one block hazard when it starts between 1.9 and 1.2 blocks before its center.
            if (next < hazardCenters.Length && Position.x >= hazardCenters[next] - 1.55f)
            {
                Player.debugJump = true;
                next++;
            }
            MaxY = Mathf.Max(MaxY, Position.y);
            yield return null;
        }
        Player.debugMove = Vector2.zero;
    }

    /// <summary>Waits until a condition is true, and fails the test when it takes longer than the timeout.</summary>
    public IEnumerator WaitFor(Func<bool> condition, float timeout, string what)
    {
        float end = Time.time + timeout;
        while (!condition() && Time.time < end) yield return null;
        NUnit.Framework.Assert.IsTrue(condition(), "Timed out while waiting for " + what + ".");
    }

    /// <summary>Climbs onto a 3D pedestal one block high and jumps from its top. It starts from the floor in front of the pedestal.</summary>
    public IEnumerator UsePedestal(float pedestalCenterX, float laneZ, int pagesAfter = 1)
    {
        float toLane = Position.z > laneZ ? -1f : 1f;
        yield return Walk(new Vector2(0f, toLane), 3f, () => Mathf.Abs(Position.z - laneZ) <= 0.1f || (toLane < 0f ? Position.z <= laneZ : Position.z >= laneZ));
        yield return Walk(Vector2.right, 6f, () => Position.x >= pedestalCenterX - 1.1f);
        yield return Walk(Vector2.right, 2f, () => Position.x >= pedestalCenterX - 0.1f, 0.6f);
        yield return Walk(Vector2.zero, 3f, () => Progress.Collected >= pagesAfter, 0.6f);
    }

    /// <summary>Walks right until x, then checks that the player got there and did not fall or touch a hazard. A Walk that runs out of time is silent,
    /// so without this check a stalled player would only fail later at an unrelated page.</summary>
    public IEnumerator ReachX(float x, string where, float seconds)
    {
        yield return Walk(Vector2.right, seconds, () => Position.x >= x || Respawns > 0);
        NUnit.Framework.Assert.AreEqual(0, Respawns, "The player fell or was hit on the way to the " + where + ".");
        NUnit.Framework.Assert.That(Position.x, NUnit.Framework.Is.GreaterThanOrEqualTo(x - 0.05f), "The player stopped at x " + Position.x + " before the " + where + ".");
    }

    /// <summary>Walks sideways in Z to a lane and stops within 0.1 of its middle. A weave field leaves a gap of only 0.2 between the capsule and the next lane.</summary>
    public IEnumerator ToLane(float laneZ)
    {
        float direction = Position.z > laneZ ? -1f : 1f;
        yield return Walk(new Vector2(0f, direction), 3f, () => direction < 0f ? Position.z <= laneZ + 0.1f : Position.z >= laneZ - 0.1f);
        NUnit.Framework.Assert.That(Position.z, NUnit.Framework.Is.EqualTo(laneZ).Within(0.15f), "The player did not stop in lane " + laneZ + ".");
    }
}
