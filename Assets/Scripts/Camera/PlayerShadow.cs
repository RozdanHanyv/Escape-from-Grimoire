using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Draws a soft shadow under the feet of the player, so the sprite of the player does not float over the ground.
// The shadow is a quad that faces the level camera, with the PlayerShadow shader on it, which draws a soft dark ellipse. A ray from the feet
// finds the ground that the player really stands over, in the colliders of the view in use, World3D in 3D and Flat2D in 2D. The shadow
// stays on that ground and becomes smaller and lighter the higher the player is.
// Over a gap in the floor there is no ground below for a moment. The shadow then stays at the height of the last ground, fainter, for a few
// blocks sideways, so it does not blink out while the player jumps across the void. It goes when the player falls under that ground or leaves it far behind.
// The quad stands half a block in front of the lane of the player, which is the front face of the blocks, so a block of a lane in front of the
// shadow hides it with the depth test, and the sprites of the player are drawn over it.
// It creates itself when play starts and keeps one instance across scene loads, like PlayerOutline. It shows only in a scene with a
// DimensionCamera and a player.
public class PlayerShadow : MonoBehaviour
{
    const string MaterialResource = "PlayerShadow";

    /// <summary>How far below the feet the ray looks for ground, in world units. Past it the player is too high and there is no shadow.</summary>
    public const float MaxDistance = 30f;

    /// <summary>The height above the ground at which the shadow is at its smallest and lightest.</summary>
    public const float FarHeight = 8f;

    /// <summary>The width of the shadow on the ground, in blocks, and the height as a share of the width.</summary>
    public const float NearWidth = 1.3f, FarWidth = 0.6f, Flatness = 0.5f;

    /// <summary>The alpha of the shadow next to the ground and at the far height.</summary>
    public const float NearAlpha = 0.6f, FarAlpha = 0.12f;

    /// <summary>How far toward the camera the quad stands from the lane of the player, so it clears the front face of the blocks.</summary>
    public const float FrontOffset = 0.55f;

    /// <summary>How far the centre of the quad stands over the ground, so the ellipse shows a little more above the edge of the block than below it.</summary>
    public const float Lift = 0.04f;

    /// <summary>The radius of the sphere that looks for the ground, a little smaller than the ground probe of the player.</summary>
    public const float FootRadius = 0.3f;

    /// <summary>How far sideways from the last ground the shadow stays over a gap, in blocks, and how strong it is there compared with on the ground.</summary>
    public const float HoldDistance = 6f, HeldStrength = 0.5f;

    // How fast the strength of the shadow moves between the held and the full value, per second, so it fades and does not jump.
    // 2 per second takes a quarter of a second from the full to the held value, which reads as a fade and not as a jump.
    const float StrengthSpeed = 2f;

    public static PlayerShadow Instance { get; private set; }

    /// <summary>The camera of the level, or null when the scene has no DimensionCamera.</summary>
    public Camera ViewCamera { get; private set; }

    /// <summary>The player that the shadow follows, or null when the scene has none.</summary>
    public PlayerController Player { get; private set; }

    /// <summary>The quad that draws the shadow.</summary>
    public MeshRenderer Quad { get; private set; }

    /// <summary>The material of the quad, a copy of the one in Resources, so a change at run time does not touch the asset.</summary>
    public Material ShadowMaterial { get; private set; }

    /// <summary>True while the shadow is drawn. It is off when there is no ground below the player.</summary>
    public bool IsShowing => Quad != null && Quad.enabled;

    /// <summary>The height of the feet above the ground at the last fit, or -1 when no ground was found.</summary>
    public float Height { get; private set; } = -1f;

    /// <summary>True while the shadow stays at the height of the last ground because the ground below the player is a gap.</summary>
    public bool IsHeld { get; private set; }

    bool bound;
    bool hasGround;
    float groundX, groundY;
    int groundMask;
    float strength = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        // Instance compares equal to null after Unity destroyed it, which is what happens to a leftover from an earlier play session.
        if (Instance != null) return;
        var holder = new GameObject("PlayerShadow");
        DontDestroyOnLoad(holder);
        holder.AddComponent<PlayerShadow>();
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
        if (ShadowMaterial != null) Destroy(ShadowMaterial);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Bind();

    void OnSceneUnloaded(Scene scene) => Bind();

    /// <summary>Looks for the camera of the level and the player, and shows the shadow when both are there. A test calls it after it builds its own.</summary>
    public void Bind()
    {
        if (Quad == null) return;
        var dimension = FindAnyObjectByType<DimensionCamera>();
        ViewCamera = dimension != null ? dimension.GetComponent<Camera>() : null;
        Player = FindAnyObjectByType<PlayerController>();
        bound = ViewCamera != null && Player != null && ShadowMaterial != null;
        Quad.enabled = false;
        hasGround = false;
        IsHeld = false;
        strength = 1f;
        if (bound) Fit();
    }

    void LateUpdate()
    {
        // A camera or a player that was destroyed without a scene event, such as one built by a test, turns the shadow off.
        if (bound && (ViewCamera == null || Player == null)) Bind();
    }

    // The quad is placed as late as possible, after the camera and the player moved in the frame.
    void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        if (bound && camera == ViewCamera) Fit();
    }

    /// <summary>The layer mask of the colliders that the player stands on in the view in use. The player collides by the mode and not by the blend, so the mask follows the mode as well.</summary>
    public static int GroundMask() => LayerMask.GetMask(DimensionManager.Mode == DimensionMode.Mode2D ? "Flat2D" : "World3D");

    /// <summary>Puts the quad on the ground below the feet of the player and sizes it by the height. A test calls it directly.</summary>
    public void Fit()
    {
        if (ViewCamera == null || Player == null || Quad == null) return;
        var controller = Player.GetComponent<CharacterController>();
        Vector3 position = Player.RenderPosition;
        float lane = Player.transform.position.z;
        float feet = controller != null ? position.y + controller.center.y - controller.height * 0.5f : position.y;
        var origin = new Vector3(position.x, feet + 0.2f + FootRadius, lane);
        // A sphere as wide as the feet of the player finds a ledge that the player still stands on when its centre is a little past the edge.
        float ground;
        int mask = GroundMask();
        if (Physics.SphereCast(origin, FootRadius, Vector3.down, out RaycastHit hit, MaxDistance + 0.2f, mask, QueryTriggerInteraction.Ignore))
        {
            ground = hit.point.y;
            hasGround = true;
            groundMask = mask;
            groundX = position.x;
            groundY = ground;
            IsHeld = false;
        }
        // The last ground only counts in the view where it was found, because the other view has other colliders.
        else if (hasGround && mask == groundMask && Mathf.Abs(position.x - groundX) <= HoldDistance && feet >= groundY - 0.1f)
        {
            // A gap below. The player is still level with or over the last ground, so the shadow stays at its height.
            ground = groundY;
            IsHeld = true;
        }
        else
        {
            // Hidden is final until real ground is found again, so a bounce back up does not bring the shadow back over a void.
            hasGround = false;
            Height = -1f;
            IsHeld = false;
            strength = 1f;
            Quad.enabled = false;
            return;
        }
        strength = Mathf.MoveTowards(strength, IsHeld ? HeldStrength : 1f, StrengthSpeed * Time.unscaledDeltaTime);
        Height = Mathf.Max(0f, feet - ground);
        float t = Mathf.Clamp01(Height / FarHeight);
        float width = Mathf.Lerp(NearWidth, FarWidth, t);
        var quad = Quad.transform;
        // The quad faces the camera and stands half a block toward it from the lane of the player.
        quad.SetPositionAndRotation(new Vector3(position.x, ground + Lift, lane - FrontOffset), ViewCamera.transform.rotation);
        quad.localScale = new Vector3(width, width * Flatness, 1f);
        ShadowMaterial.SetFloat("_Alpha", Mathf.Lerp(NearAlpha, FarAlpha, t) * strength);
        Quad.enabled = true;
    }

    void Build()
    {
        // The quad is on the Default layer and has no collider, so nothing touches it, and the silhouette camera of the outline, which sees
        // only the Player layer, does not draw it.
        var quadObject = new GameObject("ShadowQuad") { layer = 0 };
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
            Debug.LogWarning($"PlayerShadow: no material named '{MaterialResource}' in a Resources folder, so the player has no shadow.", this);
            return;
        }
        ShadowMaterial = new Material(asset) { name = "PlayerShadow (runtime)" };
        Quad.sharedMaterial = ShadowMaterial;
    }
}
