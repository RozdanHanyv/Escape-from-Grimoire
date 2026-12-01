using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PaperBackdropTests
{
    GameObject cameraObject;

    [TearDown]
    public void TearDown()
    {
        if (cameraObject != null) Object.DestroyImmediate(cameraObject);
        if (PaperBackdrop.Instance != null) PaperBackdrop.Instance.Bind();
    }

    // A level camera like the one of a level scene. Its DimensionCamera is turned off, so the test places the camera itself.
    Camera MakeLevelCamera()
    {
        cameraObject = new GameObject("LevelCamera");
        var camera = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<DimensionCamera>().enabled = false;
        return camera;
    }

    [Test]
    public void TheBackdropInstallsItselfWithItsMaterial()
    {
        Assert.IsNotNull(PaperBackdrop.Instance, "No PaperBackdrop exists after the scene loaded.");
        Assert.IsNotNull(PaperBackdrop.Instance.PaperMaterial, "The material in Resources was not found.");
        Assert.IsTrue(PaperBackdrop.Instance.PaperMaterial.shader.isSupported, "The paper shader does not run here.");
    }

    [Test]
    public void WithoutALevelCameraTheSheetIsHidden()
    {
        PaperBackdrop.Instance.Bind();
        Assert.IsNull(PaperBackdrop.Instance.ViewCamera);
        Assert.IsFalse(PaperBackdrop.Instance.IsShowing, "The sheet shows in a scene with no level camera and no menu, such as an empty scene.");
    }

    [UnityTest]
    public IEnumerator WithALevelCameraTheSheetStandsBehindEveryLaneAndNothingTouchesIt()
    {
        MakeLevelCamera();
        var backdrop = PaperBackdrop.Instance;
        backdrop.Bind();
        yield return null;
        Assert.IsTrue(backdrop.IsShowing);
        var sheet = backdrop.Sheet;
        // The deepest lane, lane 12 of Level1, ends at z 12.5.
        Assert.That(sheet.transform.position.z, Is.GreaterThan(12.5f), "The sheet is not behind every lane.");
        Assert.IsNull(sheet.GetComponent<Collider>(), "The sheet would block the player or become a 2D wall.");
        Assert.AreEqual(0, sheet.gameObject.layer, "The sheet is not on the Default layer.");
        Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, sheet.shadowCastingMode);

        Object.DestroyImmediate(cameraObject);
        yield return null;
        Assert.IsFalse(backdrop.IsShowing, "The sheet stayed after the level camera was gone.");
    }

    // Every corner of the view must land on the sheet, in the raised 3D view, in the flat 2D view and in a blended projection.
    static void AssertTheSheetCoversTheView(Camera camera)
    {
        var backdrop = PaperBackdrop.Instance;
        backdrop.Fit();
        var sheet = backdrop.Sheet.transform;
        var half = new Vector2(sheet.localScale.x, sheet.localScale.y) * 0.5f;
        foreach (var corner in new[] { new Vector3(0f, 0f), new Vector3(1f, 0f), new Vector3(0f, 1f), new Vector3(1f, 1f) })
        {
            var ray = camera.ViewportPointToRay(corner);
            var hit = ray.GetPoint((sheet.position.z - ray.origin.z) / ray.direction.z);
            Assert.That(Mathf.Abs(hit.x - sheet.position.x), Is.LessThan(half.x), "The view reaches past the side of the sheet at corner " + corner);
            Assert.That(Mathf.Abs(hit.y - sheet.position.y), Is.LessThan(half.y), "The view reaches past the top or the bottom of the sheet at corner " + corner);
        }
    }

    [UnityTest]
    public IEnumerator TheSheetCoversThe3DViewThe2DViewAndABlendedOne()
    {
        var camera = MakeLevelCamera();
        PaperBackdrop.Instance.Bind();
        yield return null;

        camera.orthographic = false;
        camera.fieldOfView = 40f;
        camera.transform.SetPositionAndRotation(new Vector3(60f, 6f, -10f), Quaternion.Euler(20f, 0f, 0f));
        AssertTheSheetCoversTheView(camera);

        camera.orthographic = true;
        camera.orthographicSize = 6f;
        camera.transform.SetPositionAndRotation(new Vector3(60f, 2.5f, -20f), Quaternion.identity);
        AssertTheSheetCoversTheView(camera);

        camera.orthographic = false;
        var blended = Matrix4x4.Perspective(40f, camera.aspect, 0.3f, 1000f);
        blended.m00 *= 0.7f;
        blended.m11 *= 0.7f;
        camera.projectionMatrix = blended;
        camera.transform.rotation = Quaternion.Euler(10f, 0f, 0f);
        AssertTheSheetCoversTheView(camera);
        camera.ResetProjectionMatrix();
    }

    // The camera must not draw the sky behind the sheet, or a pixel that the sheet misses for a frame shows the sky.
    [Test]
    public void TheCameraClearsToThePaperColorWhileTheSheetShowsAndGetsItsSkyBackAfterwards()
    {
        var camera = MakeLevelCamera();
        camera.clearFlags = CameraClearFlags.Skybox;
        var before = new Color(0.2f, 0.3f, 0.5f, 0f);
        camera.backgroundColor = before;
        PaperBackdrop.Instance.Bind();
        Assert.IsTrue(PaperBackdrop.Instance.IsShowing);
        Assert.AreEqual(CameraClearFlags.SolidColor, camera.clearFlags, "The camera still draws the sky behind the paper.");
        var paper = PaperBackdrop.Instance.PaperMaterial.GetColor("_PaperColor");
        Assert.AreEqual(paper, camera.backgroundColor, "The camera does not clear to the paper color.");

        // The level camera loses its DimensionCamera, so the sheet hides and the camera clears the way it did.
        Object.DestroyImmediate(cameraObject.GetComponent<DimensionCamera>());
        PaperBackdrop.Instance.Bind();
        Assert.IsFalse(PaperBackdrop.Instance.IsShowing);
        Assert.AreEqual(CameraClearFlags.Skybox, camera.clearFlags, "The camera did not get its sky back.");
        Assert.AreEqual(before, camera.backgroundColor, "The camera did not get its background color back.");
    }

    // Where the view of the camera meets the plane at z, found from the inverse of its matrices and not from a ray, so a blended projection
    // whose view rays do not start from one point is judged right too.
    static Vector2 PlaneHit(Camera camera, Vector2 corner, float z)
    {
        var inverse = (camera.projectionMatrix * camera.worldToCameraMatrix).inverse;
        Vector3 near = inverse.MultiplyPoint(new Vector3(corner.x, corner.y, -1f));
        Vector3 far = inverse.MultiplyPoint(new Vector3(corner.x, corner.y, 1f));
        var hit = near + (far - near) * ((z - near.z) / (far.z - near.z));
        return new Vector2(hit.x, hit.y);
    }

    static Matrix4x4 Mix(Matrix4x4 a, Matrix4x4 b, float w)
    {
        var m = new Matrix4x4();
        for (int i = 0; i < 16; i++) m[i] = Mathf.LerpUnclamped(a[i], b[i], w);
        return m;
    }

    // The switch between 3D and 2D mixes the perspective matrix with the orthographic one while the camera moves and turns, like DimensionCamera does.
    // At every step the four corners of the view have to land on the sheet.
    [UnityTest]
    public IEnumerator TheSheetCoversEveryStepOfTheBlendBetween3DAnd2D()
    {
        var camera = MakeLevelCamera();
        PaperBackdrop.Instance.Bind();
        yield return null;
        var perspective = Matrix4x4.Perspective(40f, camera.aspect, 0.3f, 1000f);
        const float size = 6f;
        var ortho = Matrix4x4.Ortho(-size * camera.aspect, size * camera.aspect, -size, size, 0.3f, 1000f);
        var focus = new Vector3(60f, 1f, 0f);
        for (int step = 1; step < 10; step++)
        {
            float t = step / 10f;
            var position = focus + Vector3.Lerp(new Vector3(0f, 5f, -10f), new Vector3(0f, 1.5f, -20f), t);
            camera.transform.SetPositionAndRotation(position, Quaternion.Euler(Mathf.Lerp(20f, 0f, t), 0f, 0f));
            float d = Mathf.Max(1f, Vector3.Dot(focus - position, camera.transform.forward));
            float w = d * t / (d * t + (1f - t));
            camera.orthographic = false;
            camera.projectionMatrix = Mix(perspective, ortho, w);

            PaperBackdrop.Instance.Fit();
            var sheet = PaperBackdrop.Instance.Sheet.transform;
            var half = new Vector2(sheet.localScale.x, sheet.localScale.y) * 0.5f;
            foreach (var corner in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) })
            {
                var hit = PlaneHit(camera, corner, sheet.position.z);
                Assert.That(Mathf.Abs(hit.x - sheet.position.x), Is.LessThan(half.x), "Step " + step + " reaches past the side of the sheet at corner " + corner);
                Assert.That(Mathf.Abs(hit.y - sheet.position.y), Is.LessThan(half.y), "Step " + step + " reaches past the top or bottom of the sheet at corner " + corner);
            }
            // The sheet is also tight, which is the view plus the overscan on each side, so a sheet that was never fitted does not pass.
            var low = PlaneHit(camera, new Vector2(-1f, -1f), sheet.position.z);
            var high = PlaneHit(camera, new Vector2(1f, 1f), sheet.position.z);
            Assert.That(sheet.localScale.x, Is.LessThan(Mathf.Abs(high.x - low.x) * 2f), "Step " + step + " has a sheet far wider than the view.");
        }
        camera.ResetProjectionMatrix();
    }

    // Runs the paper material over a 64 by 64 texture. The blit draws a quad from 0 to 1, so with cells of 0.25 the lines fall at 0.25, 0.5 and 0.75.
    static Color[] PaperRow()
    {
        var material = new Material(PaperBackdrop.Instance.PaperMaterial);
        material.SetFloat("_CellSize", 0.25f);
        material.SetFloat("_MajorEvery", 0f);
        material.SetFloat("_Crumple", 0f);
        material.SetFloat("_Grain", 0f);
        var target = RenderTexture.GetTemporary(64, 64, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        var previous = RenderTexture.active;
        Graphics.Blit(null, target, material);
        var read = new Texture2D(64, 64, TextureFormat.RGBA32, false, true);
        RenderTexture.active = target;
        read.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
        read.Apply();
        RenderTexture.active = previous;
        // Row 40 sits between the lines at 32 and 48, so only the vertical lines cross it.
        var row = read.GetPixels(0, 40, 64, 1);
        RenderTexture.ReleaseTemporary(target);
        Object.DestroyImmediate(read);
        Object.DestroyImmediate(material);
        return row;
    }

    [Test]
    public void TheShaderDrawsLinesOnTheCellEdgesAndPlainPaperBetween()
    {
        var row = PaperRow();
        // In a linear color space Unity hands the shader the linear value of a material color, and the texture is read back unconverted.
        var paper = PaperBackdrop.Instance.PaperMaterial.GetColor("_PaperColor");
        if (QualitySettings.activeColorSpace == ColorSpace.Linear) paper = paper.linear;
        Assert.That(row[24].r, Is.EqualTo(paper.r).Within(0.02f), "The middle of a cell is not plain paper.");
        Assert.That(row[32].r, Is.LessThan(row[24].r - 0.1f), "There is no line on the cell edge at the middle of the texture.");
        Assert.That(row[16].r, Is.LessThan(row[24].r - 0.1f), "There is no line on the cell edge a quarter of the way in.");
        Assert.AreEqual(1f, row[24].a, 0.01f, "The paper is not opaque.");
    }
}
