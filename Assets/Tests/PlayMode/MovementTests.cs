using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class MovementTests
{
    // The player stands on the floor, whose top is at y = 1.
    const float FloorTop = 1f;
    static readonly Vector3 Spawn = new Vector3(2.5f, FloorTop + 0.02f, 0.5f);

    TestLevel level;

    [SetUp]
    public void SetUp() => level = new TestLevel();

    [TearDown]
    public void TearDown() => level.Destroy();

    [UnityTest]
    public IEnumerator AJumpReachesAboutTheSetHeight()
    {
        level.Floor(0, 9);
        level.Start(Spawn);
        yield return level.WaitForGround();

        float start = level.Player.transform.position.y;
        float peak = start;
        level.Player.debugJump = true;
        float until = Time.time + 1.2f;
        while (Time.time < until)
        {
            yield return null;
            peak = Mathf.Max(peak, level.Player.transform.position.y);
        }

        // The tooltip asks for a height above 1 block and below 2. The integration step makes it a little lower than the setting.
        Assert.That(peak - start, Is.InRange(1.2f, 1.5f), "The jump apex is outside the expected range.");
    }

    [UnityTest]
    public IEnumerator AJumpClearsAOneBlockLedge()
    {
        level.Floor(0, 9);
        for (int x = 5; x <= 9; x++) level.Block(x, 1);
        level.Start(new Vector3(4.2f, FloorTop + 0.02f, 0.5f));
        yield return level.WaitForGround();

        level.Player.debugMove = Vector2.right;
        level.Player.debugJump = true;
        float until = Time.time + 2f;
        // Wait for the landing on the ledge, because the player is also above 0.9 while it rises, before it is over the ledge.
        while (Time.time < until && !(level.Player.IsGrounded && level.Player.transform.position.y > FloorTop + 0.9f))
            yield return null;
        level.Player.debugMove = Vector2.zero;

        var position = level.Player.transform.position;
        Assert.Greater(position.y, FloorTop + 0.9f, "The player did not get onto the ledge.");
        Assert.Greater(position.x, 5f, "The player is not on the ledge.");
    }

    [UnityTest]
    public IEnumerator ATwoBlockWallStopsThePlayerEvenWithRepeatedJumps()
    {
        level.Floor(0, 9);
        level.Column(5, 1, 2);
        level.Start(new Vector3(4.2f, FloorTop + 0.02f, 0.5f));
        yield return level.WaitForGround();

        float maxY = 0f;
        float maxX = 0f;
        level.Player.debugMove = Vector2.right;
        float until = Time.time + 3f;
        while (Time.time < until)
        {
            if (level.Player.IsGrounded) level.Player.debugJump = true;
            yield return null;
            var position = level.Player.transform.position;
            maxY = Mathf.Max(maxY, position.y);
            maxX = Mathf.Max(maxX, position.x);
        }
        level.Player.debugMove = Vector2.zero;

        // The capsule centre stops one radius (0.35) before the wall face at x = 5, so allow a small tolerance.
        Assert.Less(maxX, 5f - 0.35f + 0.05f, "The player got through the wall.");
        Assert.Less(maxY, FloorTop + 1.6f, "The player climbed higher than one jump allows.");
    }

    // The block seams of a tall wall used to let a held jump climb it in 2D mode. One jump must never go higher than its apex.
    [UnityTest]
    public IEnumerator RepeatedJumpsCannotClimbATallWallIn2D()
    {
        level.Floor(0, 9);
        level.Column(5, 1, 4);
        level.Start(new Vector3(4.2f, FloorTop + 0.02f, 0.5f));
        level.Manager.SetMode(DimensionMode.Mode2D);
        yield return TestLevel.WaitForTransition();
        yield return level.WaitForGround();

        float maxY = 0f;
        float maxX = 0f;
        level.Player.debugMove = Vector2.right;
        float until = Time.time + 4f;
        while (Time.time < until)
        {
            if (level.Player.IsGrounded) level.Player.debugJump = true;
            yield return null;
            var position = level.Player.transform.position;
            maxY = Mathf.Max(maxY, position.y);
            maxX = Mathf.Max(maxX, position.x);
        }
        level.Player.debugMove = Vector2.zero;

        // The capsule centre stops one radius (0.35) before the wall face at x = 5, so allow a small tolerance.
        Assert.Less(maxX, 5f - 0.35f + 0.05f, "The player got through the wall.");
        Assert.Less(maxY, FloorTop + 1.6f, "The player climbed the wall with repeated jumps.");
    }
}
