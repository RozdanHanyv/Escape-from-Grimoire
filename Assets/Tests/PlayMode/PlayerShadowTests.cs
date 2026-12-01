using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PlayerShadowTests
{
    GameObject cameraObject;
    TestLevel level;

    [TearDown]
    public void TearDown()
    {
        if (cameraObject != null) Object.DestroyImmediate(cameraObject);
        if (level != null) level.Destroy();
        level = null;
        if (PlayerShadow.Instance != null) PlayerShadow.Instance.Bind();
    }

    // A level like the one of the other tests, with a floor and a player that stands on it. The camera is a level camera without a target.
    IEnumerator StartLevel(Vector3 spawn)
    {
        level = new TestLevel();
        level.Floor(0, 8);
        level.Start(spawn);
        cameraObject = new GameObject("LevelCamera");
        cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<DimensionCamera>();
        yield return level.WaitForGround();
        PlayerShadow.Instance.Bind();
        yield return null;
    }

    [Test]
    public void TheShadowInstallsItselfWithItsMaterial()
    {
        Assert.IsNotNull(PlayerShadow.Instance, "No PlayerShadow exists after the scene loaded.");
        Assert.IsNotNull(PlayerShadow.Instance.ShadowMaterial, "The material in Resources was not found.");
        Assert.IsTrue(PlayerShadow.Instance.ShadowMaterial.shader.isSupported, "The shadow shader does not run here.");
    }

    [Test]
    public void WithoutALevelCameraNothingIsDrawn()
    {
        PlayerShadow.Instance.Bind();
        Assert.IsNull(PlayerShadow.Instance.ViewCamera);
        Assert.IsFalse(PlayerShadow.Instance.IsShowing, "The shadow shows in a scene with no level camera, such as the main menu.");
    }

    [UnityTest]
    public IEnumerator TheShadowLiesOnTheGroundUnderTheFeetOfThePlayerWithoutACollider()
    {
        yield return StartLevel(new Vector3(2.5f, 1.02f, 0.5f));
        var shadow = PlayerShadow.Instance;
        Assert.IsTrue(shadow.IsShowing, "There is no shadow under a player who stands on the floor.");
        Assert.IsTrue(Physics.Raycast(level.Player.transform.position + Vector3.up, Vector3.down, out var hit, 5f, LayerMask.GetMask("World3D")));
        var quad = shadow.Quad.transform;
        Assert.AreEqual(hit.point.y, quad.position.y, 0.05f, "The shadow is not on the top of the floor.");
        Assert.AreEqual(level.Player.transform.position.x, quad.position.x, 0.2f, "The shadow is not under the player.");
        Assert.Less(quad.position.z, level.Player.transform.position.z, "The shadow does not stand in front of the lane of the player.");
        Assert.IsNull(shadow.Quad.GetComponent<Collider>(), "The shadow would block the player or become a 2D wall.");
        Assert.AreEqual(0, shadow.Quad.gameObject.layer, "The shadow is not on the Default layer.");
        Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, shadow.Quad.shadowCastingMode);
        Assert.That(shadow.Height, Is.LessThan(0.3f), "The player stands on the floor, so its feet are on the ground.");
    }

    [UnityTest]
    public IEnumerator TheShadowGetsSmallerAndLighterWhenThePlayerIsHighAndKeepsTheGround()
    {
        yield return StartLevel(new Vector3(2.5f, 1.02f, 0.5f));
        var shadow = PlayerShadow.Instance;
        float groundY = shadow.Quad.transform.position.y;
        float nearWidth = shadow.Quad.transform.localScale.x;
        float nearAlpha = shadow.ShadowMaterial.GetFloat("_Alpha");

        // Lift the player 5 blocks. The CharacterController ignores a direct change of the transform, so use Teleport.
        level.Player.Teleport(level.Player.transform.position + Vector3.up * 5f);
        level.Player.ResetInterpolation();
        yield return null;
        shadow.Fit();
        Assert.IsTrue(shadow.IsShowing);
        Assert.AreEqual(groundY, shadow.Quad.transform.position.y, 0.05f, "The shadow followed the player into the air and not the ground.");
        Assert.Less(shadow.Quad.transform.localScale.x, nearWidth, "The shadow is not smaller for a high player.");
        Assert.Less(shadow.ShadowMaterial.GetFloat("_Alpha"), nearAlpha, "The shadow is not lighter for a high player.");
        Assert.That(shadow.Height, Is.GreaterThan(3f));
    }

    [UnityTest]
    public IEnumerator WithNoGroundBelowThePlayerThereIsNoShadow()
    {
        yield return StartLevel(new Vector3(2.5f, 1.02f, 0.5f));
        var shadow = PlayerShadow.Instance;
        Assert.IsTrue(shadow.IsShowing);
        // Move the player beyond the end of the floor, where nothing is below it within the reach of the ray.
        level.Player.Teleport(new Vector3(40f, 3f, 0.5f));
        level.Player.ResetInterpolation();
        yield return null;
        shadow.Fit();
        Assert.IsFalse(shadow.IsShowing, "The shadow hangs in the air where there is no ground.");
        Assert.AreEqual(-1f, shadow.Height);
    }

    // The player jumps over a gap, so for a moment there is no ground below. The shadow stays at the height of the last ground and does not blink out.
    [UnityTest]
    public IEnumerator OverAGapTheShadowStaysAtTheHeightOfTheLastGround()
    {
        yield return StartLevel(new Vector3(2.5f, 1.02f, 0.5f));
        var shadow = PlayerShadow.Instance;
        level.Player.Teleport(new Vector3(7.5f, 1.02f, 0.5f));
        level.Player.ResetInterpolation();
        yield return null;
        shadow.Fit();
        Assert.IsFalse(shadow.IsHeld, "The shadow is held while there is ground below.");
        float groundY = shadow.Quad.transform.position.y;

        float alphaOnGround = shadow.ShadowMaterial.GetFloat("_Alpha");
        level.Player.Teleport(new Vector3(9.5f, 3f, 0.5f));
        level.Player.ResetInterpolation();
        yield return null;
        // The strength moves with the time of the frame, so call Fit many times in this frame until it has settled at the held value.
        // The player falls through the gap, so the test must not wait for more frames.
        for (int i = 0; i < 400; i++) shadow.Fit();
        Assert.IsTrue(shadow.IsShowing, "The shadow blinked out over the gap.");
        Assert.IsTrue(shadow.IsHeld);
        Assert.AreEqual(groundY, shadow.Quad.transform.position.y, 0.0001f, "The shadow left the height of the last ground.");
        Assert.AreEqual(9.5f, shadow.Quad.transform.position.x, 0.01f, "The shadow does not follow the player sideways over the gap.");
        // Compare at the same height over the ground, so the fade by the height does not count.
        float t = Mathf.Clamp01(shadow.Height / PlayerShadow.FarHeight);
        float alphaWithoutFade = Mathf.Lerp(PlayerShadow.NearAlpha, PlayerShadow.FarAlpha, t);
        Assert.AreEqual(alphaWithoutFade * PlayerShadow.HeldStrength, shadow.ShadowMaterial.GetFloat("_Alpha"), 0.01f, "The shadow over the gap is not fainter.");
        Assert.Greater(alphaOnGround, 0f);

        level.Player.Teleport(new Vector3(7.5f, 1.02f, 0.5f));
        level.Player.ResetInterpolation();
        yield return null;
        shadow.Fit();
        Assert.IsFalse(shadow.IsHeld, "The shadow is still held after the player is over the ground again.");
    }

    [UnityTest]
    public IEnumerator TheShadowGoesWhenThePlayerFallsUnderTheLastGroundOrLeavesItFarBehind()
    {
        yield return StartLevel(new Vector3(2.5f, 1.02f, 0.5f));
        var shadow = PlayerShadow.Instance;
        level.Player.Teleport(new Vector3(7.5f, 1.02f, 0.5f));
        level.Player.ResetInterpolation();
        yield return null;
        shadow.Fit();

        level.Player.Teleport(new Vector3(9.5f, -3f, 0.5f));
        level.Player.ResetInterpolation();
        yield return null;
        shadow.Fit();
        Assert.IsFalse(shadow.IsShowing, "The shadow stays at the ground although the player fell under it.");
        // Hidden is final. Back up in the air over the gap, with nothing found below, the shadow does not return.
        level.Player.Teleport(new Vector3(9.5f, 3f, 0.5f));
        level.Player.ResetInterpolation();
        yield return null;
        shadow.Fit();
        Assert.IsFalse(shadow.IsShowing, "The shadow came back over a void after it was hidden.");

        level.Player.Teleport(new Vector3(7.5f, 1.02f, 0.5f));
        level.Player.ResetInterpolation();
        yield return null;
        shadow.Fit();
        level.Player.Teleport(new Vector3(7.5f + PlayerShadow.HoldDistance + 2f, 1.8f, 0.5f));
        level.Player.ResetInterpolation();
        yield return null;
        shadow.Fit();
        Assert.IsFalse(shadow.IsShowing, "The shadow stays far behind the last ground.");
    }

    [Test]
    public void TheShadowShaderDrawsASoftEllipseThatIsClearAtTheCorners()
    {
        var material = new Material(PlayerShadow.Instance.ShadowMaterial);
        material.SetFloat("_Alpha", 1f);
        var target = RenderTexture.GetTemporary(64, 64, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        var previous = RenderTexture.active;
        RenderTexture.active = target;
        GL.Clear(true, true, new Color(1f, 1f, 1f, 0f));
        Graphics.Blit(null, target, material);
        var read = new Texture2D(64, 64, TextureFormat.RGBA32, false, true);
        read.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
        read.Apply();
        RenderTexture.active = previous;
        Color centre = read.GetPixel(32, 32), corner = read.GetPixel(1, 1);
        RenderTexture.ReleaseTemporary(target);
        Object.DestroyImmediate(read);
        Object.DestroyImmediate(material);
        // The shadow is dark at the centre over a white clear, and the corner keeps the white.
        Assert.Less(centre.r, 0.4f, "The centre of the shadow is not dark.");
        Assert.Greater(corner.r, 0.95f, "The corner of the quad is not clear.");
    }
}
