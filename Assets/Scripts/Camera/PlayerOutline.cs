using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Draws a white outline around the whole silhouette of the player, like a paper cut out or a sticker.
// The player is a rig of many sprites, so an outline per sprite would also draw lines between the limbs. Instead a second camera
// renders only the Player layer into a texture, from exactly the view of the level camera, and a screen sized RawImage shows that
// texture with the PlayerOutline shader, which keeps only a ring around the silhouette. The level camera still draws the player itself.
// The view is copied right before the second camera renders, after DimensionCamera moved the level camera, so the outline stays on the
// player during the blend between 2D and 3D, when the level camera uses a blended projection matrix, and during the shake.
// It creates itself when play starts and keeps one instance across scene loads, like PauseMenu. It shows only in a scene with a DimensionCamera.
public class PlayerOutline : MonoBehaviour
{
    const string MaterialResource = "PlayerOutline";
    const string PlayerLayer = "Player";

    /// <summary>Below the HUD (0) and the pause menu (10), so their texts and their dim draw over the outline.</summary>
    public const int SortingOrder = -10;

    /// <summary>The thickness in the material is meant for a screen 1080 pixels high, and it grows and shrinks with the screen.</summary>
    public const float ReferenceHeight = 1080f;

    public static PlayerOutline Instance { get; private set; }

    /// <summary>The camera that renders only the player into Silhouette.</summary>
    public Camera SilhouetteCamera { get; private set; }

    /// <summary>The camera of the level whose view the silhouette copies, or null when the scene has no DimensionCamera.</summary>
    public Camera ViewCamera { get; private set; }

    /// <summary>The screen sized image that draws the outline.</summary>
    public RawImage Overlay { get; private set; }

    /// <summary>The texture with only the player in it. It has the size of the screen.</summary>
    public RenderTexture Silhouette { get; private set; }

    /// <summary>The material of the overlay, a copy of the one in Resources, so a change at run time does not touch the asset.</summary>
    public Material OutlineMaterial { get; private set; }

    /// <summary>True while the outline is drawn.</summary>
    public bool IsShowing => Overlay != null && Overlay.enabled;

    int playerLayer = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        // Instance compares equal to null after Unity destroyed it, which is what happens to a leftover from an earlier play session.
        if (Instance != null) return;
        var holder = new GameObject("PlayerOutline");
        DontDestroyOnLoad(holder);
        holder.AddComponent<PlayerOutline>();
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
        playerLayer = LayerMask.NameToLayer(PlayerLayer);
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
        ReleaseTexture();
        if (OutlineMaterial != null) Destroy(OutlineMaterial);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Bind();

    void OnSceneUnloaded(Scene scene) => Bind();

    /// <summary>
    /// Looks for the camera of the level and shows the outline when there is one. The scene events call it, and a test calls it
    /// after it builds its own camera.
    /// </summary>
    public void Bind()
    {
        if (SilhouetteCamera == null) return;
        var dimension = FindAnyObjectByType<DimensionCamera>();
        ViewCamera = dimension != null ? dimension.GetComponent<Camera>() : null;
        bool show = ViewCamera != null && playerLayer >= 0 && OutlineMaterial != null;
        SilhouetteCamera.enabled = show;
        Overlay.enabled = show;
        if (show) FitTexture();
    }

    void LateUpdate()
    {
        // A level camera that was destroyed without a scene event, such as one built by a test, turns the outline off.
        if (IsShowing && ViewCamera == null) Bind();
        if (IsShowing) FitTexture();
    }

    // The silhouette camera reads the view of the level camera as late as possible, after every LateUpdate of the frame.
    void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        if (camera == SilhouetteCamera) CopyView();
    }

    /// <summary>Puts the silhouette camera where the level camera is, with the same projection. A test calls it directly.</summary>
    public void CopyView()
    {
        if (ViewCamera == null) return;
        SilhouetteCamera.transform.SetPositionAndRotation(ViewCamera.transform.position, ViewCamera.transform.rotation);
        SilhouetteCamera.nearClipPlane = ViewCamera.nearClipPlane;
        SilhouetteCamera.farClipPlane = ViewCamera.farClipPlane;
        // The texture has the size of the screen, so the matrix of the level camera fits it as it is, blended or not.
        SilhouetteCamera.projectionMatrix = ViewCamera.projectionMatrix;
    }

    // Keeps the texture the size of the screen, so one pixel of the silhouette is one pixel of the screen and the outline stays sharp.
    void FitTexture()
    {
        int width = Mathf.Max(1, Screen.width), height = Mathf.Max(1, Screen.height);
        if (Silhouette != null && Silhouette.width == width && Silhouette.height == height) return;
        ReleaseTexture();
        Silhouette = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
        {
            name = "PlayerSilhouette",
            antiAliasing = 1,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point,
        };
        Silhouette.Create();
        SilhouetteCamera.targetTexture = Silhouette;
        Overlay.texture = Silhouette;
        OutlineMaterial.SetFloat("_PixelScale", height / ReferenceHeight);
    }

    void ReleaseTexture()
    {
        if (Silhouette == null) return;
        if (SilhouetteCamera != null) SilhouetteCamera.targetTexture = null;
        Silhouette.Release();
        Destroy(Silhouette);
        Silhouette = null;
    }

    void Build()
    {
        var cameraObject = new GameObject("SilhouetteCamera");
        cameraObject.transform.SetParent(transform, false);
        SilhouetteCamera = cameraObject.AddComponent<Camera>();
        // A clear background, so only the player has alpha in the texture.
        SilhouetteCamera.clearFlags = CameraClearFlags.SolidColor;
        SilhouetteCamera.backgroundColor = Color.clear;
        SilhouetteCamera.cullingMask = playerLayer >= 0 ? 1 << playerLayer : 0;
        SilhouetteCamera.allowHDR = false;
        SilhouetteCamera.allowMSAA = false;
        SilhouetteCamera.useOcclusionCulling = false;
        // Render before the level camera, so the texture of this frame is ready when the overlay draws at the end.
        SilhouetteCamera.depth = -100f;
        SilhouetteCamera.enabled = false;

        var canvas = UiBuilder.MakeCanvas(transform, "PlayerOutlineCanvas", SortingOrder);
        var imageObject = new GameObject("Outline");
        imageObject.transform.SetParent(canvas.transform, false);
        Overlay = imageObject.AddComponent<RawImage>();
        Overlay.raycastTarget = false;
        var rect = Overlay.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Overlay.enabled = false;

        var asset = Resources.Load<Material>(MaterialResource);
        if (asset == null)
        {
            Debug.LogWarning($"PlayerOutline: no material named '{MaterialResource}' in a Resources folder, so the player has no outline.", this);
            return;
        }
        OutlineMaterial = new Material(asset) { name = "PlayerOutline (runtime)" };
        Overlay.material = OutlineMaterial;
    }
}
