using UnityEngine;

// A block that is solid in only one of the two views, such as a stair that exists in 2D and vanishes in 3D.
// It puts its colliders on the layer of that view, and the collision matrix of DimensionManager does the rest.
// A collider on World3D is ignored by the player in 2D, and a collider on Flat2D is ignored in 3D.
// Place it outside the Grid. FlatColliderBuilder only projects the World3D colliders below the Grid, and a gate must not be projected.
// The renderers show only in the view where the gate is solid, so the player sees what can be stood on.
// In the other view a thin outline of the gate shows where it stands, so the player can see what to switch for. Turn it off with showOutline.
// The gate acts on every collider and every renderer below it, including triggers and renderers that another script turned off, so keep it a plain block.
public class DimensionGate : MonoBehaviour
{
    [Tooltip("The view in which this block is solid and visible.")]
    [SerializeField] DimensionMode solidIn = DimensionMode.Mode3D;
    [SerializeField] string world3DLayer = "World3D";
    [SerializeField] string flat2DLayer = "Flat2D";
    [Tooltip("Draw a thin outline of the gate in the view where it is not solid.")]
    [SerializeField] bool showOutline = true;

    // The outline is a line in the color of the gate, a little darker so it can be told from the sky and the pale blocks.
    const float OutlineWidth = 0.06f;
    const float OutlineDarkening = 0.55f;
    const float OutlineAlpha = 0.85f;
    static Material outlineMaterial;

    LineRenderer outline;

    public DimensionMode SolidIn => solidIn;

    /// <summary>The outline that shows in the view where the gate is not solid, or null when the gate has none.</summary>
    public LineRenderer Outline => outline;

    /// <summary>Changes the view in which the block is solid and moves its colliders to the matching layer.</summary>
    public void SetSolidIn(DimensionMode mode)
    {
        solidIn = mode;
        Apply();
    }

    void Awake()
    {
        BuildOutline();
        Apply();
    }

    void OnEnable()
    {
        DimensionManager.Changed += OnChanged;
        Show(DimensionManager.Mode == solidIn);
    }

    void OnDisable() => DimensionManager.Changed -= OnChanged;

    void OnChanged(DimensionMode mode) => Show(mode == solidIn);

    void Apply()
    {
        if (GetComponentInParent<FlatColliderBuilder>() != null)
            Debug.LogWarning("DimensionGate: a gate below the level Grid is projected into 2D by FlatColliderBuilder and becomes solid in both views. Move it out of the Grid.", this);
        int layer = LayerMask.NameToLayer(solidIn == DimensionMode.Mode2D ? flat2DLayer : world3DLayer);
        if (layer < 0)
        {
            Debug.LogWarning($"DimensionGate: the layer for {solidIn} is missing, so the gate keeps its layers and its renderers.", this);
            return;
        }
        foreach (var collider in GetComponentsInChildren<Collider>(true)) collider.gameObject.layer = layer;
        Show(DimensionManager.Mode == solidIn);
    }

    void Show(bool visible)
    {
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == outline) continue;
            renderer.enabled = visible;
        }
        if (outline != null) outline.enabled = !visible;
    }

    // One line that runs along all twelve edges of the box around the renderers of the gate, in world space, because a gate does not move.
    void BuildOutline()
    {
        if (!showOutline || outline != null) return;
        Bounds bounds = default;
        bool found = false;
        Color color = Color.white;
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is LineRenderer) continue;
            if (!found) { bounds = renderer.bounds; color = GateColor(renderer); found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        if (!found) return;

        var holder = new GameObject("Outline");
        holder.transform.SetParent(transform, false);
        outline = holder.AddComponent<LineRenderer>();
        outline.useWorldSpace = true;
        outline.widthMultiplier = OutlineWidth;
        outline.numCornerVertices = 2;
        outline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        outline.receiveShadows = false;
        outline.sharedMaterial = OutlineMaterial();
        var line = new Color(color.r * OutlineDarkening, color.g * OutlineDarkening, color.b * OutlineDarkening, OutlineAlpha);
        outline.startColor = outline.endColor = line;

        Vector3 min = bounds.min, max = bounds.max;
        Vector3 C(int x, int y, int z) => new Vector3(x == 0 ? min.x : max.x, y == 0 ? min.y : max.y, z == 0 ? min.z : max.z);
        // Bottom square, the first upright, the top square, then the other three uprights with the top and bottom edges they share.
        Vector3[] path =
        {
            C(0,0,0), C(1,0,0), C(1,0,1), C(0,0,1), C(0,0,0),
            C(0,1,0), C(1,1,0), C(1,0,0), C(1,1,0), C(1,1,1), C(1,0,1), C(1,1,1), C(0,1,1), C(0,0,1), C(0,1,1), C(0,1,0),
        };
        outline.positionCount = path.Length;
        outline.SetPositions(path);
    }

    static Color GateColor(Renderer renderer)
    {
        var material = renderer.sharedMaterial;
        if (material == null) return Color.white;
        if (material.HasProperty("_BaseColor")) return material.GetColor("_BaseColor");
        if (material.HasProperty("_Color")) return material.GetColor("_Color");
        return Color.white;
    }

    // Sprites/Default is always included in a build and draws a plain color with the alpha of the line, so no material asset is needed.
    static Material OutlineMaterial()
    {
        if (outlineMaterial == null) outlineMaterial = new Material(Shader.Find("Sprites/Default")) { name = "GateOutline" };
        return outlineMaterial;
    }
}
