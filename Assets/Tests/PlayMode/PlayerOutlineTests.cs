using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PlayerOutlineTests
{
    GameObject cameraObject;

    [TearDown]
    public void TearDown()
    {
        if (cameraObject != null) Object.DestroyImmediate(cameraObject);
        if (PlayerOutline.Instance != null) PlayerOutline.Instance.Bind();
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
    public IEnumerator WithALevelCameraItRendersOnlyThePlayerIntoAScreenSizedTexture()
    {
        var camera = MakeLevelCamera();
        var outline = PlayerOutline.Instance;
        outline.Bind();
        yield return null;
        Assert.AreSame(camera, outline.ViewCamera);
        Assert.IsTrue(outline.IsShowing);
        Assert.AreEqual(1 << LayerMask.NameToLayer("Player"), outline.SilhouetteCamera.cullingMask, "The silhouette camera draws more than the player.");
        Assert.AreEqual(Color.clear, outline.SilhouetteCamera.backgroundColor);
        Assert.AreSame(outline.Silhouette, outline.SilhouetteCamera.targetTexture);
        Assert.AreEqual(Screen.width, outline.Silhouette.width);
        Assert.AreEqual(Screen.height, outline.Silhouette.height);
        Assert.AreSame(outline.Silhouette, outline.Overlay.texture);
        // The HUD canvas sorts at 0 and the pause menu at 10, so both must draw over the outline.
        Assert.Less(outline.Overlay.canvas.sortingOrder, 0);
        Assert.IsFalse(outline.Overlay.raycastTarget, "The outline would catch the clicks of the menus.");

        Object.DestroyImmediate(cameraObject);
        yield return null;
        Assert.IsFalse(outline.IsShowing, "The outline stayed after the level camera was gone.");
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
