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
    LevelBot levelBot;

    [SetUp]
    public void SetUp() => level = new TestLevel();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (gateObject != null) Object.DestroyImmediate(gateObject);
        level.Destroy();
        // A test that loaded a level scene unloads it here, also when one of its assertions failed.
        if (levelBot != null) yield return levelBot.Unload();
        levelBot = null;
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

    [UnityTest]
    public IEnumerator TheOutlineOfAGateShowsOnlyInTheViewWhereTheGateIsNotSolid()
    {
        yield return StartIn(DimensionMode.Mode3D);
        var gate = AddGate(DimensionMode.Mode3D);
        Assert.IsNotNull(gate.Outline, "The gate has no outline.");
        Assert.IsFalse(OutlineShows(gate), "The outline of a 3D gate showed in 3D, where the gate itself is drawn.");

        level.Manager.SetMode(DimensionMode.Mode2D);
        Assert.IsTrue(OutlineShows(gate), "The outline of a 3D gate did not show in 2D.");
        Assert.IsFalse(gateObject.GetComponent<Renderer>().enabled, "The gate itself must stay hidden in 2D.");

        level.Manager.SetMode(DimensionMode.Mode3D);
        Assert.IsFalse(OutlineShows(gate), "The outline did not hide again in 3D.");
        Assert.IsTrue(gateObject.GetComponent<Renderer>().enabled);
    }

    // True when every line of the outline is on, and false when every line is off. A mix of both fails the test that asks.
    static bool OutlineShows(DimensionGate gate)
    {
        bool anyOn = false, anyOff = false;
        foreach (var line in gate.Outline)
        {
            if (line.enabled) anyOn = true; else anyOff = true;
        }
        Assert.IsFalse(anyOn && anyOff, "Some lines of the outline are on and some are off.");
        return anyOn;
    }

    [UnityTest]
    public IEnumerator TheOutlineIsSixThinOpaqueStrokesAlongAllTwelveEdgesJustOutsideTheGate()
    {
        yield return StartIn(DimensionMode.Mode3D);
        var gate = AddGate(DimensionMode.Mode3D);
        // The front and the back are closed loops and the four edges along Z are single segments.
        Assert.AreEqual(6, gate.Outline.Count);
        var cube = gateObject.GetComponent<Renderer>().bounds;
        float inflate = Mathf.Max(0.04f, gate.OutlineWidth * 0.5f);
        Vector3? low = null, high = null;
        int segments = 0;
        var edges = new System.Collections.Generic.HashSet<string>();
        foreach (var line in gate.Outline)
        {
            Assert.AreEqual(1f, line.startColor.a, "The outline must be opaque.");
            Assert.That(line.widthMultiplier, Is.InRange(0.05f, 0.3f), "The outline is too thin or too thick to read.");
            Assert.AreEqual(gate.OutlineWidth, line.widthMultiplier, 0.0001f);
            Assert.IsNull(line.GetComponent<Collider>(), "The outline must not block the player.");
            int count = line.positionCount;
            bool alongZ = true, inPlane = true;
            for (int i = 0; i < count; i++)
            {
                var point = line.GetPosition(i);
                low = low.HasValue ? Vector3.Min(low.Value, point) : point;
                high = high.HasValue ? Vector3.Max(high.Value, point) : point;
                int steps = line.loop ? count : count - 1;
                if (i >= steps) continue;
                var next = line.GetPosition((i + 1) % count);
                segments++;
                string ka = point.ToString("F3"), kb = next.ToString("F3");
                edges.Add(string.CompareOrdinal(ka, kb) < 0 ? ka + kb : kb + ka);
                bool zStep = Mathf.Abs(next.z - point.z) > 0.01f;
                if (zStep) inPlane = false; else alongZ = false;
            }
            // The 2D camera looks along Z, where an edge along Z is a point. A stroke that joins such an edge to another edge turns back on itself
            // on the screen and leaves a spike, so a stroke is either all along Z or all across it.
            Assert.IsTrue(alongZ || inPlane, "A stroke of the outline joins an edge along Z to an edge across it.");
        }
        Assert.AreEqual(12, segments, "The outline has more or fewer than twelve segments, so an edge is drawn twice or not at all.");
        Assert.AreEqual(12, edges.Count, "The outline does not cover the twelve edges of the box.");
        // The sides and the top stand a little outside the gate. The bottom stands a little above the floor, where a line below the surface would be hidden.
        Assert.That(low.Value.x, Is.EqualTo(cube.min.x - inflate).Within(0.001f));
        Assert.That(low.Value.z, Is.EqualTo(cube.min.z - inflate).Within(0.001f));
        Assert.That(high.Value.x, Is.EqualTo(cube.max.x + inflate).Within(0.001f));
        Assert.That(high.Value.y, Is.EqualTo(cube.max.y + inflate).Within(0.001f));
        Assert.That(high.Value.z, Is.EqualTo(cube.max.z + inflate).Within(0.001f));
        Assert.That(low.Value.y, Is.GreaterThan(cube.min.y + 0.01f), "The bottom of the outline lies in or below the plane of the floor and would be hidden by it.");
    }

    [UnityTest]
    public IEnumerator AGateThatTurnsItsOutlineOffHasNone()
    {
        yield return StartIn(DimensionMode.Mode3D);
        gateObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gateObject.SetActive(false);
        gateObject.transform.position = new Vector3(4.5f, FloorTop + 1f, 0.5f);
        var gate = gateObject.AddComponent<DimensionGate>();
        typeof(DimensionGate).GetField("showOutline", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(gate, false);
        gateObject.SetActive(true);
        Assert.IsNull(gate.Outline, "A gate with showOutline off built an outline.");
        level.Manager.SetMode(DimensionMode.Mode2D);
        Assert.IsNull(gateObject.GetComponentInChildren<LineRenderer>());
    }

    [UnityTest]
    public IEnumerator TheGatesOfLevelFiveShowTheirOutlineInTheOtherView()
    {
        level.Destroy();
        var bot = new LevelBot();
        yield return bot.Load("Level5");
        var gates = Object.FindObjectsByType<DimensionGate>(FindObjectsInactive.Exclude);
        Assert.AreEqual(12, gates.Length);
        foreach (var gate in gates)
        {
            Assert.IsNotNull(gate.Outline, gate.name + " has no outline.");
            bool solidHere = DimensionManager.Mode == gate.SolidIn;
            Assert.AreEqual(!solidHere, OutlineShows(gate), gate.name + " shows the wrong state in the first view.");
        }
        bot.Manager.SetMode(DimensionMode.Mode2D);
        yield return TestLevel.WaitForTransition();
        foreach (var gate in gates) Assert.AreEqual(gate.SolidIn != DimensionMode.Mode2D, OutlineShows(gate), gate.name + " shows the wrong state in 2D.");
        yield return bot.Unload();
        level = new TestLevel();
    }

    // The orange outline of a Gate3D is the only hint of a gate that is solid in 3D, and it has the least contrast against the sky in 2D,
    // so its line is at least twice as wide as the default line of 0.08.
    [UnityTest]
    public IEnumerator TheOutlineOfAGate3DIsWiderThanTheDefaultLine()
    {
        level.Destroy();
        levelBot = new LevelBot();
        yield return levelBot.Load("Level5");
        int checkedGates = 0;
        foreach (var gate in Object.FindObjectsByType<DimensionGate>(FindObjectsInactive.Exclude))
        {
            if (!gate.name.StartsWith("Gate3D")) continue;
            Assert.GreaterOrEqual(gate.OutlineWidth, 2f * DimensionGate.DefaultOutlineWidth - 0.0001f, gate.name + " has a thin outline.");
            foreach (var line in gate.Outline) Assert.AreEqual(gate.OutlineWidth, line.widthMultiplier, 0.0001f, gate.name + " draws a line of another width.");
            checkedGates++;
        }
        Assert.Greater(checkedGates, 0);
    }

    // The width and the distance of the outline follow the field, so a gate with a width of 0.2 draws lines of 0.2 that stand 0.1 outside the box.
    [UnityTest]
    public IEnumerator AGateWithAWiderOutlineDrawsWiderLinesThatStandFurtherOut()
    {
        yield return StartIn(DimensionMode.Mode3D);
        gateObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gateObject.SetActive(false);
        gateObject.transform.position = new Vector3(4.5f, FloorTop + 1f, 0.5f);
        var gate = gateObject.AddComponent<DimensionGate>();
        typeof(DimensionGate).GetField("outlineWidth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(gate, 0.2f);
        gateObject.SetActive(true);
        var cube = gateObject.GetComponent<Renderer>().bounds;
        Assert.AreEqual(0.2f, gate.OutlineWidth, 0.0001f);
        float lowest = float.MaxValue;
        foreach (var line in gate.Outline)
        {
            Assert.AreEqual(0.2f, line.widthMultiplier, 0.0001f);
            for (int i = 0; i < line.positionCount; i++) lowest = Mathf.Min(lowest, line.GetPosition(i).x);
        }
        Assert.AreEqual(cube.min.x - 0.1f, lowest, 0.001f, "The sides of a 0.2 outline stand 0.1 outside the gate.");
    }
}
