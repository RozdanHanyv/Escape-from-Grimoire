using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Puts a sheet of graph paper behind the level in place of the sky. The sheet is a quad at a fixed depth behind every lane, drawn with
// the PaperBackdrop shader, which draws the grid without a texture in world units. Right before the level camera renders, the quad moves
// and grows to cover exactly what the camera sees at that depth, so it fills the screen in the 3D view, in the 2D view and during the
// blend between them. The grid stays put in the world while the quad moves, so the sheet drifts a little behind the level in the 3D view,
// and in the 2D view its lines run along the edges of the blocks.
// The sky of the scene stays as it is, so the ambient light of the level does not change; the sheet only covers it.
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
        if (IsShowing) Fit();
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
    /// Moves and sizes the sheet to cover what the level camera sees at Depth, with Overscan on each side. It casts the rays of the four corners
    /// of the view through the projection of the camera, so it also fits the blended projection of the switch between 2D and 3D. A test calls it directly.
    /// </summary>
    public void Fit()
    {
        if (ViewCamera == null) return;
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        foreach (var corner in new[] { new Vector3(0f, 0f), new Vector3(1f, 0f), new Vector3(0f, 1f), new Vector3(1f, 1f) })
        {
            var ray = ViewCamera.ViewportPointToRay(corner);
            // The camera looks along +Z and never yaws, so every ray of the view reaches the sheet. A ray that does not would leave the sheet as it was.
            if (ray.direction.z <= 1e-4f) return;
            var hit = ray.GetPoint((Depth - ray.origin.z) / ray.direction.z);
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
