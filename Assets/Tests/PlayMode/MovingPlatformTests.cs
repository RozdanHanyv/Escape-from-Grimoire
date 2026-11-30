using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class MovingPlatformTests
{
    TestLevel level;
    GameObject platformObject;

    [SetUp]
    public void SetUp() => level = new TestLevel();

    [TearDown]
    public void TearDown()
    {
        if (platformObject != null) Object.DestroyImmediate(platformObject);
        level.Destroy();
    }

    // A 2 by 1 by 1 slab whose top is at y = 1, so a player placed at y = 1.02 stands on it. It is built outside the level root,
    // because FlatColliderBuilder projects every World3D box below its own object, and a moving block must not be projected.
    MovingPlatform MakePlatform(Vector3 center, Vector3 travel, float speed)
    {
        platformObject = new GameObject("Platform") { layer = 0 };
        platformObject.transform.position = center;
        platformObject.SetActive(false);
        var block = new GameObject("Block") { layer = LayerMask.NameToLayer("World3D") };
        block.transform.SetParent(platformObject.transform, false);
        block.AddComponent<BoxCollider>().size = new Vector3(2f, 1f, 1f);
        var platform = platformObject.AddComponent<MovingPlatform>();
        platform.Configure(travel, speed, 0f);
        platformObject.SetActive(true);
        return platform;
    }

    // The slab floats over a gap, so only the platform can carry the player. It starts under the player.
    IEnumerator StartOnPlatform(Vector3 travel, float speed)
    {
        level.Floor(0, 2);
        level.Start(new Vector3(6.5f, 1.02f, 0.5f));
        MakePlatform(new Vector3(6.5f, 0.5f, 0.5f), travel, speed);
        yield return level.WaitForGround();
    }

    [UnityTest]
    public IEnumerator ThePlatformSlidesToTheEndOfItsTravelAndBack()
    {
        level.Floor(0, 2);
        level.Start(new Vector3(1.5f, 1.02f, 0.5f));
        var platform = MakePlatform(new Vector3(6.5f, 0.5f, 0.5f), new Vector3(4f, 0f, 0f), 8f);
        float max = 0f;
        // 8 blocks per second over 4 blocks, so 1.2 seconds is two full legs and a bit, and the platform is not at the end then.
        float until = Time.time + 1.2f;
        while (Time.time < until)
        {
            yield return null;
            max = Mathf.Max(max, platform.transform.position.x);
        }
        Assert.That(max, Is.EqualTo(10.5f).Within(0.05f), "The platform did not reach the end of its travel.");
        Assert.That(platform.transform.position.x, Is.LessThan(10.45f), "The platform did not turn around.");
    }

    [UnityTest]
    public IEnumerator ThePlayerIsCarriedSidewaysIn3D()
    {
        yield return StartOnPlatform(new Vector3(6f, 0f, 0f), 2f);
        float startX = level.Player.transform.position.x;
        yield return new WaitForSeconds(1.5f);
        Assert.That(level.Player.transform.position.x - startX, Is.GreaterThan(2f), "The player stayed behind when the platform moved.");
        Assert.IsTrue(level.Player.IsGrounded, "The player lost the platform.");
        Assert.That(level.Player.transform.position.y, Is.EqualTo(1f).Within(0.1f));
    }

    [UnityTest]
    public IEnumerator ThePlayerIsCarriedSidewaysIn2D()
    {
        yield return StartOnPlatform(new Vector3(6f, 0f, 0f), 2f);
        Assert.IsTrue(level.Manager.Toggle(), "The switch to 2D was refused.");
        yield return TestLevel.WaitForTransition();
        float startX = level.Player.transform.position.x;
        yield return new WaitForSeconds(1f);
        Assert.That(level.Player.transform.position.x - startX, Is.GreaterThan(1f), "The player stayed behind in 2D.");
        Assert.IsTrue(level.Player.IsGrounded, "The player fell through the platform in 2D.");
    }

    [UnityTest]
    public IEnumerator ThePlayerIsCarriedUpwards()
    {
        yield return StartOnPlatform(new Vector3(0f, 4f, 0f), 2f);
        float startY = level.Player.transform.position.y;
        yield return new WaitForSeconds(1.5f);
        Assert.That(level.Player.transform.position.y - startY, Is.GreaterThan(2f), "The player was left behind by a rising platform.");
        Assert.IsTrue(level.Player.IsGrounded);
    }

    [UnityTest]
    public IEnumerator ThePlayerStopsMovingWithThePlatformAfterAJump()
    {
        yield return StartOnPlatform(new Vector3(8f, 0f, 0f), 2f);
        level.Player.debugJump = true;
        yield return new WaitForSeconds(0.25f);
        // The platform keeps moving while the player is in the air, and the player keeps only its own speed.
        float x0 = level.Player.transform.position.x;
        float platformX0 = platformObject.transform.position.x;
        yield return new WaitForSeconds(0.2f);
        Assert.That(platformObject.transform.position.x - platformX0, Is.GreaterThan(0.3f));
        Assert.That(level.Player.transform.position.x - x0, Is.LessThan(0.1f), "A player in the air was still pulled sideways by the platform.");
    }

    [Test]
    public void ThePlatformBuildsItsOwnFlatColliderUnderTheBlock()
    {
        level.Floor(0, 2);
        level.Start(new Vector3(1.5f, 1.02f, 0.5f));
        MakePlatform(new Vector3(6.5f, 0.5f, 0.5f), Vector3.right, 1f);
        var flat = platformObject.transform.Find("Block/Flat2D collider");
        Assert.IsNotNull(flat, "No 2D collider was built below the block.");
        Assert.AreEqual(LayerMask.NameToLayer("Flat2D"), flat.gameObject.layer);
        Assert.That(flat.GetComponent<BoxCollider>().size.z, Is.GreaterThan(100f), "The 2D collider is not stretched along Z.");
    }
}
