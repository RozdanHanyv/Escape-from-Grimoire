using System.Collections.Generic;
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
    [Tooltip("Width of the outline in blocks. A gate that is only a hint against a light sky needs a wider line.")]
    [SerializeField, Range(0.04f, 0.3f)] float outlineWidth = DefaultOutlineWidth;

    // The outline is a line in the color of the gate, darker so that it is easier to see against the sky and the pale blocks.
    // A wider line is easier to spot but does not raise the contrast, which stays below 3 to 1 for the orange line on the sea band behind some gates.
    // The line is opaque, because a translucent line is drawn twice where two strokes meet and the doubled part would look darker.
    public const float DefaultOutlineWidth = 0.08f;
    const float OutlineDarkening = 0.6f;
    // The line sits this far outside the box on the sides and the top, and this far above the bottom, so its edges do not lie in the same
    // plane as the floor and the blocks next to the gate. A line below the surface of the floor would be hidden by it.
    // It is at least half the width of the line, so a wider line also stands further out and keeps its inner edge flush with the gate.
    const float MinOutlineInflate = 0.04f;
    static Material outlineMaterial;

    LineRenderer[] outline;

    /// <summary>The width of the outline lines in blocks.</summary>
    public float OutlineWidth => outlineWidth;

    public DimensionMode SolidIn => solidIn;

    /// <summary>The lines of the outline that show in the view where the gate is not solid, or null when the gate has none.</summary>
    public IReadOnlyList<LineRenderer> Outline => outline;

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
            if (renderer is LineRenderer) continue;
            renderer.enabled = visible;
        }
        if (outline != null) foreach (var line in outline) line.enabled = !visible;
    }

    // Six strokes that run along all twelve edges of the box around the renderers of the gate, in world space, because a gate does not move or turn.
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

        float inflate = Mathf.Max(MinOutlineInflate, outlineWidth * 0.5f);
        var holder = new GameObject("Outline");
        holder.transform.SetParent(transform, false);
        var lineColor = new Color(color.r * OutlineDarkening, color.g * OutlineDarkening, color.b * OutlineDarkening, 1f);

        Vector3 min = bounds.min - Vector3.one * inflate, max = bounds.max + Vector3.one * inflate;
        min.y = bounds.min.y + inflate;
        Vector3 C(int x, int y, int z) => new Vector3(x == 0 ? min.x : max.x, y == 0 ? min.y : max.y, z == 0 ? min.z : max.z);
        // The 2D camera looks straight along Z, so an edge along Z is a point on the screen, and a stroke that joins it to another edge would
        // turn back on itself there and leave a spike. So the front and the back are two closed loops and the four edges along Z are single segments.
        var front = new[] { C(0,0,0), C(1,0,0), C(1,1,0), C(0,1,0) };
        var back = new[] { C(0,0,1), C(1,0,1), C(1,1,1), C(0,1,1) };
        var strokes = new[]
        {
            front,
            back,
            new[] { C(0,0,0), C(0,0,1) },
            new[] { C(1,0,0), C(1,0,1) },
            new[] { C(1,1,0), C(1,1,1) },
            new[] { C(0,1,0), C(0,1,1) },
        };
        outline = new LineRenderer[strokes.Length];
        for (int i = 0; i < strokes.Length; i++)
        {
            var part = new GameObject("Line" + i);
            part.transform.SetParent(holder.transform, false);
            var line = part.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = i < 2;
            line.widthMultiplier = outlineWidth;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = OutlineMaterial();
            line.startColor = line.endColor = lineColor;
            line.positionCount = strokes[i].Length;
            line.SetPositions(strokes[i]);
            outline[i] = line;
        }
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
