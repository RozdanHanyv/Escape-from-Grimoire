using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class LaneSnapTests
{
    // The player stands on the floor, whose top is at y = 1.
    const float FloorTop = 1f;
    static readonly Vector3 Spawn = new Vector3(1.5f, FloorTop + 0.02f, 0.5f);

    TestLevel level;

    [SetUp]
    public void SetUp() => level = new TestLevel();

    [TearDown]
    public void TearDown() => level.Destroy();

    // Walks right in 2D until the player passes x, then lets go so the player stops there.
    IEnumerator WalkRightIn2D(float x)
    {
        Assert.IsTrue(level.Manager.Toggle(), "The switch to 2D was refused.");
        yield return TestLevel.WaitForTransition();
        level.Player.debugMove = Vector2.right;
        float until = Time.time + 3f;
        while (level.Player.transform.position.x < x && Time.time < until) yield return null;
        level.Player.debugMove = Vector2.zero;
        yield return new WaitForSeconds(0.3f);
    }

    IEnumerator BackTo3D()
    {
        Assert.IsTrue(level.Manager.Toggle(), "The switch back to 3D was refused.");
        yield return TestLevel.WaitForTransition();
        yield return new WaitForSeconds(0.3f);
    }

    [UnityTest]
    public IEnumerator BackIn3DThePlayerMovesToTheLaneOfTheFloorTheyStoodOnIn2D()
    {
        // In 3D the floor of lane 0 ends at x = 4 and the rest of the way is on lane 4. In 2D they join into one floor.
        for (int x = 0; x <= 3; x++) level.Block(x, 0, 0);
        for (int x = 4; x <= 9; x++) level.Block(x, 0, 4);
        level.Start(Spawn);
        yield return level.WaitForGround();

        yield return WalkRightIn2D(7f);
        yield return BackTo3D();

        Vector3 position = level.Player.transform.position;
        Assert.AreEqual(4.5f, position.z, 0.01f, "The player should move onto lane 4, where the floor under them is in 3D.");
        Assert.AreEqual(FloorTop, position.y, 0.1f, "The player should stand on the floor and not fall.");
        Assert.IsTrue(level.Player.IsGrounded);
    }

    [UnityTest]
    public IEnumerator BackIn3DThePlayerStaysOnTheirLaneWhenItHasTheFloor()
    {
        // Both lanes have floor under x = 7, so the player must not be pulled to the other one.
        level.Floor(0, 9);
        for (int x = 4; x <= 9; x++) level.Block(x, 0, 4);
        level.Start(Spawn);
        yield return level.WaitForGround();

        yield return WalkRightIn2D(7f);
        yield return BackTo3D();

        Assert.AreEqual(0.5f, level.Player.transform.position.z, 0.01f, "The player should keep lane 0.");
        Assert.IsTrue(level.Player.IsGrounded);
    }
}
