using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class DimensionGateTests
{
    // The player stands on the floor, whose top is at y = 1.
    const float FloorTop = 1f;
    static readonly Vector3 Spawn = new Vector3(1.5f, FloorTop + 0.02f, 0.5f);

    TestLevel level;
    GameObject gateObject;

    [SetUp]
    public void SetUp() => level = new TestLevel();

    [TearDown]
    public void TearDown()
    {
        if (gateObject != null) Object.DestroyImmediate(gateObject);
        level.Destroy();
    }

    // A cube 1 wide, 2 tall and 3 deep with a collider and a renderer, standing on the floor at x = 4 to 5 and outside the level root.
    DimensionGate AddGate(DimensionMode solidIn)
    {
        gateObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gateObject.name = "Gate";
        gateObject.transform.position = new Vector3(4.5f, FloorTop + 1f, 0.5f);
        gateObject.transform.localScale = new Vector3(1f, 2f, 3f);
        var gate = gateObject.AddComponent<DimensionGate>();
        gate.SetSolidIn(solidIn);
        return gate;
    }

    IEnumerator WalkRightFor(float seconds)
    {
        level.Player.debugMove = Vector2.right;
        float until = Time.time + seconds;
        while (Time.time < until) yield return null;
        level.Player.debugMove = Vector2.zero;
    }

    IEnumerator StartIn(DimensionMode mode)
    {
        level.Floor(0, 9);
        level.Start(Spawn);
        yield return level.WaitForGround();
        if (mode == DimensionMode.Mode2D)
        {
            level.Manager.SetMode(DimensionMode.Mode2D);
            yield return TestLevel.WaitForTransition();
        }
    }

    [UnityTest]
    public IEnumerator AGateThatIsSolidIn3DStopsThePlayerIn3D()
    {
        yield return StartIn(DimensionMode.Mode3D);
        AddGate(DimensionMode.Mode3D);
        yield return WalkRightFor(1.5f);
        Assert.That(level.Player.transform.position.x, Is.InRange(3f, 4f), "The 3D gate did not stop the player in front of it in 3D.");
    }

    [UnityTest]
    public IEnumerator AGateThatIsSolidIn3DLetsThePlayerThroughIn2D()
    {
        yield return StartIn(DimensionMode.Mode2D);
        AddGate(DimensionMode.Mode3D);
        yield return WalkRightFor(1.5f);
        Assert.That(level.Player.transform.position.x, Is.GreaterThan(5.5f), "The player did not pass a 3D gate in 2D.");
    }

    [UnityTest]
    public IEnumerator AGateThatIsSolidIn2DStopsThePlayerIn2D()
    {
        yield return StartIn(DimensionMode.Mode2D);
        AddGate(DimensionMode.Mode2D);
        yield return WalkRightFor(1.5f);
        Assert.That(level.Player.transform.position.x, Is.InRange(3f, 4f), "The 2D gate did not stop the player in front of it in 2D.");
    }

    [UnityTest]
    public IEnumerator AGateThatIsSolidIn2DLetsThePlayerThroughIn3D()
    {
        yield return StartIn(DimensionMode.Mode3D);
        AddGate(DimensionMode.Mode2D);
        yield return WalkRightFor(1.5f);
        Assert.That(level.Player.transform.position.x, Is.GreaterThan(5.5f), "The player did not pass a 2D gate in 3D.");
    }

    [UnityTest]
    public IEnumerator TheSwitchTo3DIsRefusedInsideA3DGate()
    {
        yield return StartIn(DimensionMode.Mode2D);
        AddGate(DimensionMode.Mode3D);
        // The player walks through the gate in 2D and stops inside it.
        level.Player.Teleport(new Vector3(4.5f, FloorTop + 0.02f, 0.5f));
        yield return new WaitForSeconds(0.2f);

        Assert.IsFalse(level.Manager.Toggle(), "The switch to 3D should be refused while the player is inside a 3D gate.");
        Assert.AreEqual(DimensionMode.Mode2D, DimensionManager.Mode);
    }

    [UnityTest]
    public IEnumerator TheSwitchTo3DIsAllowedOutsideAGate()
    {
        yield return StartIn(DimensionMode.Mode2D);
        AddGate(DimensionMode.Mode3D);
        Assert.IsTrue(level.Manager.Toggle(), "The switch to 3D should work when the player is clear of the gate.");
    }

    [UnityTest]
    public IEnumerator TheSwitchTo2DIsRefusedInsideA2DGate()
    {
        yield return StartIn(DimensionMode.Mode3D);
        AddGate(DimensionMode.Mode2D);
        level.Player.Teleport(new Vector3(4.5f, FloorTop + 0.02f, 0.5f));
        yield return new WaitForSeconds(0.2f);

        Assert.IsFalse(level.Manager.Toggle(), "The switch to 2D should be refused while the player is inside a 2D gate.");
        Assert.AreEqual(DimensionMode.Mode3D, DimensionManager.Mode);
    }

    [UnityTest]
    public IEnumerator ChangingTheViewOfAGateMovesItsColliders()
    {
        yield return StartIn(DimensionMode.Mode3D);
        var gate = AddGate(DimensionMode.Mode3D);
        Assert.AreEqual(LayerMask.NameToLayer("World3D"), gateObject.layer);

        gate.SetSolidIn(DimensionMode.Mode2D);
        Assert.AreEqual(DimensionMode.Mode2D, gate.SolidIn);
        Assert.AreEqual(LayerMask.NameToLayer("Flat2D"), gateObject.layer, "The collider did not move to the layer of the new view.");
    }

    [UnityTest]
    public IEnumerator AGateThatWasInactiveDuringASwitchShowsTheRightStateWhenItComesBack()
    {
        yield return StartIn(DimensionMode.Mode3D);
        var gate = AddGate(DimensionMode.Mode3D);
        var renderer = gate.GetComponent<Renderer>();

        gateObject.SetActive(false);
        level.Manager.SetMode(DimensionMode.Mode2D);
        gateObject.SetActive(true);
        Assert.IsFalse(renderer.enabled, "A 3D gate that comes back during 2D must stay hidden.");
    }

    [UnityTest]
    public IEnumerator TheGateIsOnlyDrawnInTheViewWhereItIsSolid()
    {
        yield return StartIn(DimensionMode.Mode3D);
        var gate = AddGate(DimensionMode.Mode3D);
        var renderer = gate.GetComponent<Renderer>();
        Assert.IsTrue(renderer.enabled, "A 3D gate should be drawn in 3D.");

        level.Manager.SetMode(DimensionMode.Mode2D);
        Assert.IsFalse(renderer.enabled, "A 3D gate should be hidden in 2D.");

        level.Manager.SetMode(DimensionMode.Mode3D);
        Assert.IsTrue(renderer.enabled, "A 3D gate should be drawn again in 3D.");
    }
}
