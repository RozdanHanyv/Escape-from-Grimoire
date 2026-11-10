using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum DimensionMode { Mode2D, Mode3D }

// Holds the current gameplay dimension (2D side view or free 3D), toggles it,
// and drives the shared 0..1 transition value the camera animates with.
// Projected 2D colliders come later.
[DefaultExecutionOrder(-100)]
public class DimensionManager : MonoBehaviour
{
    public static DimensionManager Instance { get; private set; }
    public static event Action<DimensionMode> Changed;

    /// <summary>Current mode, or 3D when no manager exists in the scene.</summary>
    public static DimensionMode Mode => Instance != null ? Instance.Current : DimensionMode.Mode3D;

    /// <summary>Linear transition progress: 0 = fully 3D, 1 = fully 2D.</summary>
    public static float Blend2D => Instance != null ? Instance.blend : 0f;

    /// <summary>True while the camera is moving between modes.</summary>
    public static bool IsTransitioning => Instance != null && Instance.blend != Instance.TargetBlend;

    [SerializeField] InputActionAsset actions;
    [SerializeField] string toggleActionPath = "Player/ToggleDimension";
    [SerializeField] DimensionMode startMode = DimensionMode.Mode3D;
    [SerializeField, Min(0.01f)] float transitionDuration = 0.6f;

    public DimensionMode Current { get; private set; }

    InputAction toggle;
    float blend;

    float TargetBlend => Current == DimensionMode.Mode2D ? 1f : 0f;

    void Awake()
    {
        Instance = this;
        Current = startMode;
        blend = TargetBlend;
        if (actions != null) toggle = actions.FindAction(toggleActionPath);
        if (toggle == null) Debug.LogWarning($"DimensionManager: action '{toggleActionPath}' not found.", this);
    }

    void OnEnable()
    {
        if (toggle == null) return;
        toggle.performed += OnToggle;
        toggle.Enable();
    }

    void OnDisable()
    {
        if (toggle != null) toggle.performed -= OnToggle;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        blend = Mathf.MoveTowards(blend, TargetBlend, Time.unscaledDeltaTime / transitionDuration);
    }

    void OnToggle(InputAction.CallbackContext _) => Toggle();

    /// <summary>Switches mode; ignored while a transition is still playing.</summary>
    public void Toggle()
    {
        if (IsTransitioning) return;
        SetMode(Current == DimensionMode.Mode2D ? DimensionMode.Mode3D : DimensionMode.Mode2D);
    }

    public void SetMode(DimensionMode mode)
    {
        if (mode == Current) return;
        Current = mode;
        Changed?.Invoke(mode);
    }
}
