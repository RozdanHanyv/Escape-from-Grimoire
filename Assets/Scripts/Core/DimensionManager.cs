using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum DimensionMode { Mode2D, Mode3D }

// Holds the current gameplay dimension (2D side view or free 3D) and toggles it.
// The camera flip animation and projected 2D colliders come later.
[DefaultExecutionOrder(-100)]
public class DimensionManager : MonoBehaviour
{
    public static DimensionManager Instance { get; private set; }
    public static event Action<DimensionMode> Changed;

    /// <summary>Current mode, or 3D when no manager exists in the scene.</summary>
    public static DimensionMode Mode => Instance != null ? Instance.Current : DimensionMode.Mode3D;

    [SerializeField] InputActionAsset actions;
    [SerializeField] string toggleActionPath = "Player/ToggleDimension";
    [SerializeField] DimensionMode startMode = DimensionMode.Mode3D;

    public DimensionMode Current { get; private set; }

    InputAction toggle;

    void Awake()
    {
        Instance = this;
        Current = startMode;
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

    void OnToggle(InputAction.CallbackContext _) => Toggle();

    public void Toggle() =>
        SetMode(Current == DimensionMode.Mode2D ? DimensionMode.Mode3D : DimensionMode.Mode2D);

    public void SetMode(DimensionMode mode)
    {
        if (mode == Current) return;
        Current = mode;
        Changed?.Invoke(mode);
    }
}
