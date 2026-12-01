using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Draws a white outline around the whole silhouette of the player, like a paper cut out or a sticker.
// The player is a rig of many sprites, so an outline per sprite would also draw lines between the limbs. Instead a second camera
// renders only the Player layer into a texture, from exactly the view of the level camera, and the PlayerOutline shader keeps only
// a ring around that silhouette. The level camera still draws the player itself.
// The ring is drawn on a quad in the world, which faces the level camera and stands at the depth of the player, so a block, the grass
// or a plant in front of the player hides the ring the way it hides the sprites. A screen overlay would draw the ring over everything.
// Both cameras are set up right before they render, after DimensionCamera moved the level camera, so the outline stays on the player
// during the blend between 2D and 3D, when the level camera uses a blended projection matrix, and during the shake.
// It creates itself when play starts and keeps one instance across scene loads, like PauseMenu. It shows only in a scene with a
// DimensionCamera and a player.
public class PlayerOutline : MonoBehaviour
{
    const string MaterialResource = "PlayerOutline";
    const string PlayerLayer = "Player";

    /// <summary>The thickness in the material is meant for a screen 1080 pixels high, and it grows and shrinks with the screen.</summary>
    public const float ReferenceHeight = 1080f;

    /// <summary>How far the quad reaches past the sprites of the player on each side, in world units. The ring is far thinner than this.</summary>
    public const float Margin = 0.75f;

    public static PlayerOutline Instance { get; private set; }

    /// <summary>The camera that renders only the player into Silhouette.</summary>
    public Camera SilhouetteCamera { get; private set; }

    /// <summary>The camera of the level whose view the silhouette copies, or null when the scene has no DimensionCamera.</summary>
    public Camera ViewCamera { get; private set; }

    /// <summary>The player that the outline follows, or null when the scene has none.</summary>
    public PlayerController Player { get; private set; }

    /// <summary>The quad in the world that draws the ring.</summary>
    public MeshRenderer Quad { get; private set; }

    /// <summary>The texture with only the player in it. It has the size of the screen.</summary>
    public RenderTexture Silhouette { get; private set; }

    /// <summary>The material of the quad, a copy of the one in Resources, so a change at run time does not touch the asset.</summary>
    public Material OutlineMaterial { get; private set; }

    /// <summary>True while the outline is drawn.</summary>
    public bool IsShowing => Quad != null && Quad.enabled;

    int playerLayer = -1;
    Renderer[] playerRenderers = new Renderer[0];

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
    /// Looks for the camera of the level and the player, and shows the outline when both are there. The scene events call it,
    /// and a test calls it after it builds its own camera and player.
    /// </summary>
    public void Bind()
    {
        if (SilhouetteCamera == null) return;
        var dimension = FindAnyObjectByType<DimensionCamera>();
        ViewCamera = dimension != null ? dimension.GetComponent<Camera>() : null;
        Player = FindAnyObjectByType<PlayerController>();
        playerRenderers = Player != null ? Player.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
        bool show = ViewCamera != null && Player != null && playerLayer >= 0 && OutlineMaterial != null;
        SilhouetteCamera.enabled = show;
        Quad.enabled = show;
        if (show)
        {
            FitTexture();
            FitQuad();
        }
    }

    void LateUpdate()
    {
        // A camera or a player that was destroyed without a scene event, such as one built by a test, turns the outline off.
        if (IsShowing && (ViewCamera == null || Player == null)) Bind();
        if (IsShowing) FitTexture();
    }

    // Each camera is set up as late as possible, after every LateUpdate of the frame.
    void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        if (camera == SilhouetteCamera) CopyView();
        else if (camera == ViewCamera && IsShowing) FitQuad();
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

    /// <summary>
    /// Puts the quad over the sprites of the player, facing the level camera, a margin wider than them on each side.
    /// Its centre is the centre of the sprites, so it stands at the depth of the player. A test calls it directly.
    /// </summary>
    public void FitQuad()
    {
        if (ViewCamera == null || Player == null) return;
        bool found = false;
        var bounds = new Bounds(Player.transform.position, Vector3.zero);
        foreach (var renderer in playerRenderers)
        {
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
            if (found) bounds.Encapsulate(renderer.bounds);
            else { bounds = renderer.bounds; found = true; }
        }
        // The camera never yaws and pitches at most a little, so a square as big as the widest side of the sprites covers them from any view.
        float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) + 2f * Margin;
        var quad = Quad.transform;
        quad.SetPositionAndRotation(bounds.center, ViewCamera.transform.rotation);
        quad.localScale = new Vector3(size, size, 1f);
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
        OutlineMaterial.mainTexture = Silhouette;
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
        // Render before the level camera, so the texture of this frame is ready when the level camera draws the quad.
        SilhouetteCamera.depth = -100f;
        SilhouetteCamera.enabled = false;

        // The quad is on the Default layer: the level camera draws it, and the silhouette camera, which sees only the Player layer, does not.
        // It has no collider, so it never touches the player or the 2D collision.
        var quadObject = new GameObject("OutlineQuad") { layer = 0 };
        quadObject.transform.SetParent(transform, false);
        quadObject.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        Quad = quadObject.AddComponent<MeshRenderer>();
        Quad.shadowCastingMode = ShadowCastingMode.Off;
        Quad.receiveShadows = false;
        Quad.lightProbeUsage = LightProbeUsage.Off;
        Quad.reflectionProbeUsage = ReflectionProbeUsage.Off;
        Quad.enabled = false;

        var asset = Resources.Load<Material>(MaterialResource);
        if (asset == null)
        {
            Debug.LogWarning($"PlayerOutline: no material named '{MaterialResource}' in a Resources folder, so the player has no outline.", this);
            return;
        }
        OutlineMaterial = new Material(asset) { name = "PlayerOutline (runtime)" };
        Quad.sharedMaterial = OutlineMaterial;
    }
}
