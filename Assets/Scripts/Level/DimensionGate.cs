using UnityEngine;

// A block that is solid in only one of the two views, such as a stair that exists in 2D and vanishes in 3D.
// It puts its colliders on the layer of that view, and the collision matrix of DimensionManager does the rest.
// A collider on World3D is ignored by the player in 2D, and a collider on Flat2D is ignored in 3D.
// Place it outside the Grid. FlatColliderBuilder only projects the World3D colliders below the Grid, and a gate must not be projected.
// The renderers show only in the view where the gate is solid, so the player sees what can be stood on.
public class DimensionGate : MonoBehaviour
{
    [Tooltip("The view in which this block is solid and visible.")]
    [SerializeField] DimensionMode solidIn = DimensionMode.Mode3D;
    [SerializeField] string world3DLayer = "World3D";
    [SerializeField] string flat2DLayer = "Flat2D";

    public DimensionMode SolidIn => solidIn;

    /// <summary>Changes the view in which the block is solid and moves its colliders to the matching layer.</summary>
    public void SetSolidIn(DimensionMode mode)
    {
        solidIn = mode;
        Apply();
    }

    void Awake() => Apply();

    void OnEnable()
    {
        DimensionManager.Changed += OnChanged;
        Show(DimensionManager.Mode == solidIn);
    }

    void OnDisable() => DimensionManager.Changed -= OnChanged;

    void OnChanged(DimensionMode mode) => Show(mode == solidIn);

    void Apply()
    {
        int layer = LayerMask.NameToLayer(solidIn == DimensionMode.Mode2D ? flat2DLayer : world3DLayer);
        if (layer >= 0)
            foreach (var collider in GetComponentsInChildren<Collider>(true)) collider.gameObject.layer = layer;
        else
            Debug.LogWarning($"DimensionGate: the layer for {solidIn} is missing, so the gate is solid in both views.", this);
        Show(DimensionManager.Mode == solidIn);
    }

    void Show(bool visible)
    {
        foreach (var renderer in GetComponentsInChildren<Renderer>(true)) renderer.enabled = visible;
    }
}
