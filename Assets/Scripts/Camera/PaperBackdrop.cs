using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Puts a sheet of graph paper behind the level in place of the sky. The sheet is a quad at a fixed depth behind every lane, drawn with
// the PaperBackdrop shader, which draws the grid without a texture in world units. Right before the level camera renders, the quad moves
// and grows to cover exactly what the camera sees at that depth, so it fills the screen in the 3D view, in the 2D view and during the
// blend between them. The grid stays put in the world while the quad moves, so the sheet drifts a little behind the level in the 3D view,
// and in the 2D view its lines run along the edges of the blocks.
// While the sheet shows, the camera clears to the paper color and does not draw the sky. The sky stays in the scene settings, so the ambient light of
// the level does not change.
// It creates itself when play starts and keeps one instance across scene loads, like PlayerOutline. It shows in a scene with a DimensionCamera,
// and in the main menu scene, where the credits screen sits on it and the black title screen covers it.
public class PaperBackdrop : MonoBehaviour
{
    const string MaterialResource = "PaperBackdrop";

    /// <summary>The depth of the sheet. The deepest lane of a level is 12, in Level1, so 30 is behind every block.</summary>
    public const float Depth = 30f;

    /// <summary>How much larger than the view the sheet is on each side, as a share of the view, so its edge never shows during a shake.</summary>
    public const float Overscan = 0.1f;

    public static PaperBackdrop Instance { get; private set; }

    /// <summary>The camera of the level or of the main menu, or null when the scene has neither.</summary>
    public Camera ViewCamera { get; private set; }

    /// <summary>The quad that draws the sheet.</summary>
    public MeshRenderer Sheet { get; private set; }

    /// <summary>The material of the sheet, a copy of the one in Resources, so a change at run time does not touch the asset.</summary>
    public Material PaperMaterial { get; private set; }

    /// <summary>True while the sheet is drawn.</summary>
    public bool IsShowing => Sheet != null && Sheet.enabled;

    // The camera that was set to clear to the paper color, and how it cleared before, so Bind can give it back.
    Camera clearedCamera;
    CameraClearFlags clearedFlags;
    Color clearedColor;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        // Instance compares equal to null after Unity destroyed it, which is what happens to a leftover from an earlier play session.
        if (Instance != null) return;
        var holder = new GameObject("PaperBackdrop");
        DontDestroyOnLoad(holder);
        holder.AddComponent<PaperBackdrop>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Awake runs before OnEnable, so a disabled duplicate never subscribes while it waits to be destroyed.
            enabled = false;
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Build();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        Bind();
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
    }

    void OnDestroy()
    {
        RestoreClear();
        if (Instance == this) Instance = null;
        if (PaperMaterial != null) Destroy(PaperMaterial);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Bind();

    void OnSceneUnloaded(Scene scene) => Bind();

    /// <summary>Looks for the camera of the level or of the main menu and shows the sheet when there is one. The scene events call it, and a test calls it after it builds its own camera.</summary>
    public void Bind()
    {
        if (Sheet == null) return;
        var dimension = FindAnyObjectByType<DimensionCamera>();
        ViewCamera = dimension != null ? dimension.GetComponent<Camera>() : null;
        // The main menu has no DimensionCamera. Its camera looks straight ahead like a level camera, so the sheet fits it the same way.
        if (ViewCamera == null && FindAnyObjectByType<MainMenu>() != null) ViewCamera = Camera.main;
        Sheet.enabled = ViewCamera != null && PaperMaterial != null;
        if (clearedCamera != ViewCamera || !IsShowing) RestoreClear();
        if (IsShowing)
        {
            ClearToPaper();
            Fit();
        }
    }

    // The camera clears to the color of the paper and does not draw the sky. A pixel that the sheet misses for a frame, such as in the
    // middle of the switch between 2D and 3D, then shows paper and not the sky. The sky still lights the level, because the ambient light
    // reads the sky of the scene and not the clear of the camera.
    void ClearToPaper()
    {
        if (clearedCamera == ViewCamera) return;
        clearedCamera = ViewCamera;
        clearedFlags = ViewCamera.clearFlags;
        clearedColor = ViewCamera.backgroundColor;
        ViewCamera.clearFlags = CameraClearFlags.SolidColor;
        ViewCamera.backgroundColor = PaperMaterial.GetColor("_PaperColor");
    }

    void RestoreClear()
    {
        // The camera is gone when its scene unloaded, and then there is nothing to give back.
        if (clearedCamera != null)
        {
            clearedCamera.clearFlags = clearedFlags;
            clearedCamera.backgroundColor = clearedColor;
        }
        clearedCamera = null;
    }

    void LateUpdate()
    {
        // A level camera that was destroyed without a scene event, such as one built by a test, turns the sheet off.
        if (IsShowing && ViewCamera == null) Bind();
    }

    // The sheet follows the view as late as possible, after DimensionCamera moved the camera in its LateUpdate.
    void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        if (camera == ViewCamera && IsShowing) Fit();
    }

    /// <summary>
    /// Moves and sizes the sheet to cover what the level camera sees at Depth, with Overscan on each side. For each corner of the view it solves
    /// which point of the plane at Depth the projection of the camera puts on that corner. This uses the matrices of the camera and no ray, so it is exact
    /// for the blended projection of the switch between 2D and 3D, where the view rays no longer start from one point. A test calls it directly.
    /// </summary>
    public void Fit()
    {
        if (ViewCamera == null) return;
        var viewProjection = ViewCamera.projectionMatrix * ViewCamera.worldToCameraMatrix;
        Vector4 row0 = viewProjection.GetRow(0), row1 = viewProjection.GetRow(1), row3 = viewProjection.GetRow(3);
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        foreach (var corner in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) })
        {
            // A point (X, Y, Depth) lands on the corner (cx, cy) when clip.x = cx * clip.w and clip.y = cy * clip.w. That is two linear equations in X and Y.
            Vector4 a = row0 - corner.x * row3, b = row1 - corner.y * row3;
            float determinant = a.x * b.y - a.y * b.x;
            // A zero determinant means the plane is edge on to the view, which a level camera never is. The sheet then stays as it was.
            if (Mathf.Abs(determinant) < 1e-6f) return;
            float ra = -(a.z * Depth + a.w), rb = -(b.z * Depth + b.w);
            var hit = new Vector2((ra * b.y - a.y * rb) / determinant, (a.x * rb - ra * b.x) / determinant);
            min = Vector2.Min(min, hit);
            max = Vector2.Max(max, hit);
        }
        var size = max - min;
        var sheet = Sheet.transform;
        sheet.SetPositionAndRotation(new Vector3((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f, Depth), Quaternion.identity);
        sheet.localScale = new Vector3(size.x * (1f + 2f * Overscan), size.y * (1f + 2f * Overscan), 1f);
    }

    void Build()
    {
        // The built in quad faces -Z, toward the camera. It is on the Default layer and has no collider, so nothing touches it,
        // and the silhouette camera of the outline, which sees only the Player layer, does not draw it.
        var sheetObject = new GameObject("PaperSheet") { layer = 0 };
        sheetObject.transform.SetParent(transform, false);
        sheetObject.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        Sheet = sheetObject.AddComponent<MeshRenderer>();
        Sheet.shadowCastingMode = ShadowCastingMode.Off;
        Sheet.receiveShadows = false;
        Sheet.lightProbeUsage = LightProbeUsage.Off;
        Sheet.reflectionProbeUsage = ReflectionProbeUsage.Off;
        Sheet.enabled = false;

        var asset = Resources.Load<Material>(MaterialResource);
        if (asset == null)
        {
            Debug.LogWarning($"PaperBackdrop: no material named '{MaterialResource}' in a Resources folder, so the level keeps its sky.", this);
            return;
        }
        PaperMaterial = new Material(asset) { name = "PaperBackdrop (runtime)" };
        Sheet.sharedMaterial = PaperMaterial;
    }
}
