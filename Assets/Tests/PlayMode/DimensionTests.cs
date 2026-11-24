using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class DimensionTests
{
    const float FloorTop = 1f;

    TestLevel level;
    int blocked;

    void CountBlocked(DimensionMode _) => blocked++;

    [SetUp]
    public void SetUp()
    {
        level = new TestLevel();
        blocked = 0;
        DimensionManager.ToggleBlocked += CountBlocked;
    }

    [TearDown]
    public void TearDown()
    {
        DimensionManager.ToggleBlocked -= CountBlocked;
        level.Destroy();
    }

    [UnityTest]
    public IEnumerator TheSwitchTo2DWorksOnOpenGroundAndSwitchesTheCollision()
    {
        level.Floor(0, 9);
        level.Start(new Vector3(2.5f, FloorTop + 0.02f, 0.5f));
        yield return level.WaitForGround();

        Assert.AreEqual(DimensionMode.Mode3D, DimensionManager.Mode);
        Assert.IsTrue(Physics.GetIgnoreLayerCollision(LayerMask.NameToLayer("Player"), LayerMask.NameToLayer("Flat2D")), "Flat2D must be ignored in 3D.");
        Assert.IsFalse(Physics.GetIgnoreLayerCollision(LayerMask.NameToLayer("Player"), LayerMask.NameToLayer("World3D")), "World3D must collide in 3D.");

        Assert.IsTrue(level.Manager.Toggle(), "The switch to 2D was refused on open ground.");
        yield return TestLevel.WaitForTransition();

        Assert.AreEqual(DimensionMode.Mode2D, DimensionManager.Mode);
        Assert.AreEqual(1f, DimensionManager.Blend2D, 0.001f);
        Assert.IsFalse(Physics.GetIgnoreLayerCollision(LayerMask.NameToLayer("Player"), LayerMask.NameToLayer("Flat2D")), "Flat2D must collide in 2D.");
        Assert.IsTrue(Physics.GetIgnoreLayerCollision(LayerMask.NameToLayer("Player"), LayerMask.NameToLayer("World3D")), "World3D must be ignored in 2D.");
        Assert.AreEqual(0, blocked);
    }

    [UnityTest]
    public IEnumerator TheSwitchTo2DIsRefusedInsideAProjectedBlock()
    {
        level.Floor(0, 9);
        // This block is three layers in front of the player, so it does not touch the player in 3D.
        // Seen from the front it sits exactly where the player stands.
        level.Block(5, 1, -3);
        level.Start(new Vector3(5.5f, FloorTop + 0.02f, 0.5f));
        yield return level.WaitForGround();

        Assert.IsFalse(level.Manager.Toggle(), "The switch was allowed inside a projected block.");
        Assert.AreEqual(DimensionMode.Mode3D, DimensionManager.Mode);
        Assert.AreEqual(1, blocked, "ToggleBlocked should be raised once.");
        Assert.IsFalse(DimensionManager.IsTransitioning);
    }

    [UnityTest]
    public IEnumerator ASecondSwitchIsIgnoredWhileTheFirstOneRuns()
    {
        level.Floor(0, 9);
        level.Start(new Vector3(2.5f, FloorTop + 0.02f, 0.5f));
        yield return level.WaitForGround();

        Assert.IsTrue(level.Manager.Toggle());
        Assert.IsTrue(DimensionManager.IsTransitioning);
        Assert.IsFalse(level.Manager.Toggle(), "A switch started during a transition.");
        yield return TestLevel.WaitForTransition();
    }

    [UnityTest]
    public IEnumerator TheFlatCollidersCoverTheProjectedCellsAndNothingElse()
    {
        // Floor, a column in front of the player's plane, and a single block behind it.
        level.Floor(0, 9);
        level.Column(5, 1, 3, -2);
        level.Block(7, 1, 2);
        level.Start(new Vector3(2.5f, FloorTop + 0.02f, 0.5f));
        yield return null;

        int flat = LayerMask.NameToLayer("Flat2D");
        for (int x = 0; x <= 9; x++)
        {
            for (int y = 0; y <= 4; y++)
            {
                bool expected = y == 0 || (x == 5 && y >= 1 && y <= 3) || (x == 7 && y == 1);
                bool covered = Physics.CheckBox(new Vector3(x + 0.5f, y + 0.5f, 0f), new Vector3(0.4f, 0.4f, 0.4f), Quaternion.identity, 1 << flat, QueryTriggerInteraction.Ignore);
                Assert.AreEqual(expected, covered, $"Cell ({x}, {y}) should be {(expected ? "covered" : "empty")} in the flat collision.");
            }
        }
        Assert.Greater(level.Builder.ColliderCount, 0);
    }

    // A column of blocks must become one box and not one box for each block, because the seams between stacked boxes let a held jump climb a wall.
    [UnityTest]
    public IEnumerator ATallColumnBecomesOneFlatBox()
    {
        level.Floor(0, 9);
        level.Column(5, 1, 3);
        level.Start(new Vector3(2.5f, FloorTop + 0.02f, 0.5f));
        yield return null;

        // One box for the floor row and one for the column.
        Assert.AreEqual(2, level.Builder.ColliderCount);
    }
}
