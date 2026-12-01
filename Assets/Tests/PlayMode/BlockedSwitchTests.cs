using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class BlockedSwitchTests
{
    // The player stands on the floor, whose top is at y = 1.
    static readonly Vector3 Spawn = new Vector3(2.5f, 1.02f, 0.5f);

    TestLevel level;
    ISettingsStore previousStore;
    GameObject cameraObject;
    Func<DimensionMode, bool> refuse;

    [SetUp]
    public void SetUp()
    {
        // The shake can be switched off in the settings, and the saved choice of the machine must not change these checks.
        previousStore = GameSettings.Store;
        GameSettings.Store = new MemorySettingsStore();
        level = new TestLevel();
    }

    [TearDown]
    public void TearDown()
    {
        // The validator list is static, so a leftover entry would refuse every switch in the next test.
        if (refuse != null) DimensionManager.Validators.Remove(refuse);
        if (cameraObject != null) UnityEngine.Object.DestroyImmediate(cameraObject);
        level.Destroy();
        GameSettings.Store = previousStore;
    }

    DimensionCamera StartScene()
    {
        level.Floor(0, 5);
        level.Start(Spawn);
        cameraObject = new GameObject("Camera");
        cameraObject.AddComponent<Camera>();
        var follow = cameraObject.AddComponent<DimensionCamera>();
        follow.Target = level.Player.transform;
        return follow;
    }

    [UnityTest]
    public IEnumerator ARefusedSwitchShakesTheCameraSidewaysAndThenSettles()
    {
        var follow = StartScene();
        yield return level.WaitForGround();
        yield return new WaitForSeconds(1f);
        float rest = follow.transform.position.x;

        refuse = _ => false;
        DimensionManager.Validators.Add(refuse);
        Assert.IsFalse(level.Manager.Toggle(), "The refused switch should not start.");

        float widest = 0f;
        float until = Time.unscaledTime + 0.25f;
        while (Time.unscaledTime < until)
        {
            yield return null;
            widest = Mathf.Max(widest, Mathf.Abs(follow.transform.position.x - rest));
        }
        Assert.That(widest, Is.GreaterThan(0.05f), "The camera did not shake after a refused switch.");

        yield return new WaitForSecondsRealtime(0.4f);
        Assert.That(follow.transform.position.x, Is.EqualTo(rest).Within(0.005f), "The camera did not settle after the shake.");
    }

    [UnityTest]
    public IEnumerator AnAcceptedSwitchDoesNotShakeTheCamera()
    {
        var follow = StartScene();
        yield return level.WaitForGround();
        yield return new WaitForSeconds(1f);
        float rest = follow.transform.position.x;

        Assert.IsTrue(level.Manager.Toggle(), "The switch should be allowed in an open level.");
        float widest = 0f;
        float until = Time.unscaledTime + 0.25f;
        while (Time.unscaledTime < until)
        {
            yield return null;
            widest = Mathf.Max(widest, Mathf.Abs(follow.transform.position.x - rest));
        }
        Assert.That(widest, Is.LessThan(0.01f), "An allowed switch moved the camera sideways.");
    }
}
