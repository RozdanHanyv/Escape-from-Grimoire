using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PlayerOutlineTests
{
    GameObject cameraObject;
    TestLevel level;
    RenderTexture target;
    GameObject blockObject;
    Material blockMaterial;

    [TearDown]
    public void TearDown()
    {
        if (blockObject != null) Object.DestroyImmediate(blockObject);
        if (blockMaterial != null) Object.DestroyImmediate(blockMaterial);
        if (cameraObject != null) cameraObject.GetComponent<Camera>().targetTexture = null;
        if (target != null) { target.Release(); Object.DestroyImmediate(target); }
        if (cameraObject != null) Object.DestroyImmediate(cameraObject);
        if (level != null) level.Destroy();
        level = null;
        // The backdrop comes back after the camera is gone, so its Bind finds no camera and leaves the sheet off.
        if (PaperBackdrop.Instance != null)
        {
            PaperBackdrop.Instance.enabled = true;
            PaperBackdrop.Instance.Bind();
        }
        if (PlayerOutline.Instance != null) PlayerOutline.Instance.Bind();
    }

    // A player like the one of a level, with a drawn body 1 wide and 2 high standing in for the sprites of the rig.
    Renderer MakePlayer()
    {
        level = new TestLevel();
        level.Floor(0, 5);
        level.Start(new Vector3(2.5f, 1.02f, 0f));
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.layer = LayerMask.NameToLayer("Player");
        body.transform.SetParent(level.Player.transform, false);
        body.transform.localPosition = new Vector3(0f, 1f, 0f);
        body.transform.localScale = new Vector3(1f, 2f, 0.1f);
        return body.GetComponent<Renderer>();
    }

    // A level camera like the one of a level scene. DimensionCamera needs no target to run.
    Camera MakeLevelCamera()
    {
        cameraObject = new GameObject("LevelCamera");
        var camera = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<DimensionCamera>();
        return camera;
    }

    [Test]
    public void TheOutlineInstallsItselfWithItsMaterial()
    {
        Assert.IsNotNull(PlayerOutline.Instance, "No PlayerOutline exists after the scene loaded.");
        Assert.IsNotNull(PlayerOutline.Instance.OutlineMaterial, "The material in Resources was not found.");
        Assert.IsTrue(PlayerOutline.Instance.OutlineMaterial.shader.isSupported, "The outline shader does not run here.");
    }

    [Test]
    public void WithoutALevelCameraNothingIsDrawn()
    {
        var outline = PlayerOutline.Instance;
        outline.Bind();
        Assert.IsNull(outline.ViewCamera);
        Assert.IsFalse(outline.IsShowing, "The outline shows in a scene with no level camera, such as the main menu.");
        Assert.IsFalse(outline.SilhouetteCamera.enabled, "The silhouette camera renders with nothing to follow.");
    }

    [UnityTest]
    public IEnumerator WithoutAPlayerNothingIsDrawn()
    {
        MakeLevelCamera();
        var outline = PlayerOutline.Instance;
        outline.Bind();
        yield return null;
        Assert.IsNull(outline.Player);
        Assert.IsFalse(outline.IsShowing, "The outline shows in a scene with no player.");
    }

    [UnityTest]
    public IEnumerator WithALevelCameraAndAPlayerItRendersOnlyThePlayerIntoAScreenSizedTexture()
    {
        var camera = MakeLevelCamera();
        MakePlayer();
        var outline = PlayerOutline.Instance;
        outline.Bind();
        yield return null;
        Assert.AreSame(camera, outline.ViewCamera);
        Assert.AreSame(level.Player, outline.Player);
        Assert.IsTrue(outline.IsShowing);
        Assert.AreEqual(1 << LayerMask.NameToLayer("Player"), outline.SilhouetteCamera.cullingMask, "The silhouette camera draws more than the player.");
        Assert.AreEqual(Color.clear, outline.SilhouetteCamera.backgroundColor);
        Assert.AreSame(outline.Silhouette, outline.SilhouetteCamera.targetTexture);
        Assert.AreEqual(Screen.width, outline.Silhouette.width);
        Assert.AreEqual(Screen.height, outline.Silhouette.height);
        Assert.AreSame(outline.Silhouette, outline.OutlineMaterial.mainTexture);

        Object.DestroyImmediate(cameraObject);
        yield return null;
        Assert.IsFalse(outline.IsShowing, "The outline stayed after the level camera was gone.");
    }

    // The ring is drawn in the world, so the depth of a block, the grass or a plant in front of the player hides it like it hides the sprites.
    [UnityTest]
    public IEnumerator TheRingIsAQuadInTheWorldThatNothingCollidesWithAndTheSilhouetteCameraDoesNotSee()
    {
        MakeLevelCamera();
        MakePlayer();
        var outline = PlayerOutline.Instance;
        outline.Bind();
        yield return null;
        var quad = outline.Quad;
        Assert.IsTrue(quad.enabled);
        Assert.IsNull(quad.GetComponent<Canvas>());
        Assert.IsNull(quad.GetComponentInParent<Canvas>(), "The ring is drawn on a screen overlay, which draws over the whole world.");
        Assert.IsNull(quad.GetComponent<Collider>(), "The quad of the ring would block the player.");
        int layer = quad.gameObject.layer;
        Assert.AreNotEqual(LayerMask.NameToLayer("Player"), layer, "The silhouette camera would draw the quad into its own texture.");
        Assert.AreNotEqual(LayerMask.NameToLayer("World3D"), layer);
        Assert.AreNotEqual(LayerMask.NameToLayer("Flat2D"), layer);
        Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, quad.shadowCastingMode, "The quad of the ring casts a shadow.");
        // Transparent, so it draws after the blocks and the plants and is tested against their depth.
        Assert.GreaterOrEqual(outline.OutlineMaterial.renderQueue, 3000);
    }

    [UnityTest]
    public IEnumerator TheQuadCoversTheSpritesOfThePlayerAtTheirDepthAndFacesTheCamera()
    {
        var camera = MakeLevelCamera();
        var body = MakePlayer();
        var outline = PlayerOutline.Instance;
        outline.Bind();
        yield return null;
        camera.GetComponent<DimensionCamera>().enabled = false;
        camera.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
        outline.FitQuad();

        var quad = outline.Quad.transform;
        var bounds = body.bounds;
        Assert.That(Vector3.Distance(bounds.center, quad.position), Is.LessThan(1e-3f), "The quad is not at the centre and the depth of the player.");
        Assert.That(Quaternion.Angle(camera.transform.rotation, quad.rotation), Is.LessThan(0.01f), "The quad does not face the camera.");
        Assert.That(quad.localScale.x, Is.GreaterThanOrEqualTo(bounds.size.y + 2f * PlayerOutline.Margin - 1e-3f), "The quad is smaller than the player and its ring.");
        Assert.AreEqual(quad.localScale.x, quad.localScale.y, 1e-4f);
    }

    // During the blend between 2D and 3D the level camera uses a matrix that is neither perspective nor orthographic.
    [UnityTest]
    public IEnumerator TheSilhouetteCameraCopiesTheViewAndABlendedProjection()
    {
        var camera = MakeLevelCamera();
        var outline = PlayerOutline.Instance;
        outline.Bind();
        yield return null;
        camera.enabled = false; // Keep DimensionCamera from moving it again before the copy.
        camera.GetComponent<DimensionCamera>().enabled = false;
        camera.transform.SetPositionAndRotation(new Vector3(3f, 4f, -9f), Quaternion.Euler(15f, 0f, 0f));
        var blended = Matrix4x4.Perspective(40f, camera.aspect, 0.3f, 1000f);
        blended.m00 *= 0.5f;
        blended.m32 = -0.4f;
        camera.projectionMatrix = blended;

        outline.CopyView();
        var copy = outline.SilhouetteCamera;
        Assert.That(Vector3.Distance(camera.transform.position, copy.transform.position), Is.LessThan(1e-4f));
        Assert.That(Quaternion.Angle(camera.transform.rotation, copy.transform.rotation), Is.LessThan(0.01f));
        for (int i = 0; i < 16; i++)
            Assert.AreEqual(blended[i], copy.projectionMatrix[i], 1e-5f, "The projection differs at element " + i);
    }

    // Counts the pixels that are plain white in a strip just left of the body, on the row through the middle of the body.
    // The background is black and the block is red, so only the ring can be white there.
    static int CountWhiteLeftOfTheBody(RenderTexture texture, Camera camera, Bounds body)
    {
        var read = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
        var previous = RenderTexture.active;
        RenderTexture.active = texture;
        read.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
        read.Apply();
        RenderTexture.active = previous;
        Vector3 edge = camera.WorldToScreenPoint(new Vector3(body.min.x, body.center.y, body.center.z));
        int y = Mathf.RoundToInt(edge.y);
        int count = 0;
        // The ring is 8 pixels thick on a 1080 pixel screen and grows with the height. The body is gray and the strip ends at its edge, so only the ring can be white.
        int strip = Mathf.CeilToInt(8f * texture.height / 1080f) + 4;
        for (int x = Mathf.FloorToInt(edge.x) - strip; x < Mathf.FloorToInt(edge.x) + 1; x++)
        {
            if (x < 0 || x >= texture.width) continue;
            var pixel = read.GetPixel(x, y);
            if (pixel.r > 0.9f && pixel.g > 0.9f && pixel.b > 0.9f) count++;
        }
        Object.DestroyImmediate(read);
        return count;
    }

    // A block in front of the player hides the ring behind it, because the ring is a quad in the world and not an overlay on the screen.
    // The same view without the block shows the ring, so the test cannot pass because the ring was never drawn.
    [UnityTest]
    public IEnumerator ABlockInFrontOfThePlayerHidesTheRingBehindIt()
    {
        var camera = MakeLevelCamera();
        var body = MakePlayer();
        var outline = PlayerOutline.Instance;
        outline.Bind();
        yield return null;

        // The paper sheet and the follow camera would change the colors and the view, so both stand still for this test.
        if (PaperBackdrop.Instance != null)
        {
            PaperBackdrop.Instance.enabled = false;
            PaperBackdrop.Instance.Sheet.enabled = false;
        }
        camera.GetComponent<DimensionCamera>().enabled = false;
        camera.ResetProjectionMatrix();
        camera.orthographic = true;
        camera.orthographicSize = 4f;
        camera.transform.SetPositionAndRotation(new Vector3(2.5f, 2f, -10f), Quaternion.identity);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        // The silhouette texture has the size of the screen, so the level camera draws into a texture of that size and the two line up.
        target = new RenderTexture(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height), 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = target;

        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();
        int withoutBlock = CountWhiteLeftOfTheBody(target, camera, body.bounds);
        Assert.Greater(withoutBlock, 0, "The ring is not drawn into the texture of the level camera, so the test has nothing to hide (a screen overlay is not drawn there either).");

        // An opaque shader that writes depth, so the cube hides the ring by depth and not by the order of drawing.
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        Assert.IsNotNull(shader, "The URP Unlit shader is missing.");
        blockMaterial = new Material(shader);
        blockMaterial.SetColor("_BaseColor", Color.red);
        blockObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(blockObject.GetComponent<Collider>());
        blockObject.GetComponent<Renderer>().sharedMaterial = blockMaterial;
        // One unit wide and one lane in front of the player, over the strip where the ring is.
        blockObject.transform.position = new Vector3(body.bounds.min.x - 0.2f, body.bounds.center.y, body.bounds.center.z - 1.5f);

        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();
        int withBlock = CountWhiteLeftOfTheBody(target, camera, body.bounds);
        Assert.AreEqual(0, withBlock, "The ring shows over a block that stands in front of the player.");

        // The same cube one lane behind the player hides nothing, so the ring was hidden by the depth of the cube and not by its presence.
        blockObject.transform.position += new Vector3(0f, 0f, 3f);
        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();
        Assert.Greater(CountWhiteLeftOfTheBody(target, camera, body.bounds), 0, "The ring is gone when the block stands behind the player, so the block did not hide it by depth.");
    }

    // Runs the outline material over a 64 by 64 texture with an opaque 16 by 16 square in the middle and reads the row through its centre.
    static Color[] OutlineRow(float thickness, float edgeWidth)
    {
        var source = new Texture2D(64, 64, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[64 * 64];
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
                pixels[y * 64 + x] = x >= 24 && x < 40 && y >= 24 && y < 40 ? Color.red : Color.clear;
        source.SetPixels(pixels);
        source.Apply();

        var material = new Material(PlayerOutline.Instance.OutlineMaterial);
        material.SetFloat("_Thickness", thickness);
        material.SetFloat("_EdgeWidth", edgeWidth);
        material.SetFloat("_PixelScale", 1f);
        var target = RenderTexture.GetTemporary(64, 64, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        var previous = RenderTexture.active;
        // A temporary texture keeps whatever was in it, and the shader blends over it, so start from clear.
        RenderTexture.active = target;
        GL.Clear(true, true, Color.clear);
        Graphics.Blit(source, target, material);

        var read = new Texture2D(64, 64, TextureFormat.RGBA32, false, true);
        RenderTexture.active = target;
        read.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
        read.Apply();
        RenderTexture.active = previous;
        var row = read.GetPixels(0, 32, 64, 1);

        RenderTexture.ReleaseTemporary(target);
        Object.DestroyImmediate(source);
        Object.DestroyImmediate(read);
        Object.DestroyImmediate(material);
        return row;
    }

    [Test]
    public void TheShaderDrawsAWhiteRingOutsideTheShapeAndNothingInsideOrFarAway()
    {
        var row = OutlineRow(thickness: 4f, edgeWidth: 0f);
        Assert.Less(row[32].a, 0.01f, "The outline draws over the inside of the shape, which the level camera already draws.");
        Assert.Greater(row[22].a, 0.99f, "There is no outline 2 pixels left of the shape.");
        Assert.Greater(row[42].a, 0.99f, "There is no outline 2 pixels right of the shape.");
        Assert.Greater(row[22].r, 0.99f, "The outline is not white.");
        Assert.Less(row[10].a, 0.01f, "The outline reaches 14 pixels away, past its thickness of 4.");
    }

    // The second style: a white ring and a thin dark line around it.
    [Test]
    public void AnEdgeWidthAddsADarkLineAroundTheWhiteRing()
    {
        var row = OutlineRow(thickness: 4f, edgeWidth: 3f);
        Assert.Greater(row[22].r, 0.99f, "The ring next to the shape is not white.");
        Assert.Greater(row[18].a, 0.99f, "There is no dark line 6 pixels from the shape.");
        Assert.Less(row[18].r, 0.5f, "The line 6 pixels from the shape is not dark.");
        Assert.Less(row[15].a, 0.01f, "The dark line reaches 9 pixels away, past 4 plus 3.");
    }
}
