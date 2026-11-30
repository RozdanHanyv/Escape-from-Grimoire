using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum DimensionMode { Mode2D, Mode3D }

// Holds the current gameplay dimension (2D side view or free 3D), toggles it,
// drives the shared 0..1 transition value the camera animates with, and swaps which
// collision the player uses: World3D cubes in 3D, projected Flat2D colliders in 2D.
[DefaultExecutionOrder(-100)]
public class DimensionManager : MonoBehaviour
{
    public static DimensionManager Instance { get; private set; }
    public static event Action<DimensionMode> Changed;

    /// <summary>Raised when Toggle() is refused by a validator. Argument is the mode that was refused.</summary>
    public static event Action<DimensionMode> ToggleBlocked;

    /// <summary>Checks run before Toggle(); any returning false refuses the switch to that mode.</summary>
    public static readonly List<Func<DimensionMode, bool>> Validators = new List<Func<DimensionMode, bool>>();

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

    [Header("Collision layers")]
    [SerializeField] string playerLayer = "Player";
    [SerializeField] string world3DLayer = "World3D";
    [SerializeField] string flat2DLayer = "Flat2D";

    public DimensionMode Current { get; private set; }

    InputAction toggle;
    float blend;

    float TargetBlend => Current == DimensionMode.Mode2D ? 1f : 0f;

    void Awake()
    {
        Instance = this;
        Current = startMode;
        blend = TargetBlend;
        ApplyCollision(Current);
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
        // IgnoreLayerCollision edits the project's collision matrix in the editor: restore the 3D default.
        ApplyCollision(DimensionMode.Mode3D);
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        blend = Mathf.MoveTowards(blend, TargetBlend, Time.unscaledDeltaTime / transitionDuration);
    }

    void OnToggle(InputAction.CallbackContext _) => Toggle();

    /// <summary>
    /// Switches mode. Ignored while a transition is playing; refused (raising ToggleBlocked)
    /// when any validator rejects the target mode.
    /// </summary>
    /// <returns>True when the switch started.</returns>
    public bool Toggle()
    {
        if (IsTransitioning) return false;
        var target = Current == DimensionMode.Mode2D ? DimensionMode.Mode3D : DimensionMode.Mode2D;
        foreach (var validator in Validators)
        {
            if (validator != null && !validator(target))
            {
                ToggleBlocked?.Invoke(target);
                return false;
            }
        }
        SetMode(target);
        return true;
    }

    /// <summary>
    /// Forces a mode without running validators. With instant, the camera skips the transition
    /// (used when respawning).
    /// </summary>
    public void SetMode(DimensionMode mode, bool instant = false)
    {
        if (mode != Current)
        {
            Current = mode;
            ApplyCollision(mode);
            Changed?.Invoke(mode);
        }
        if (instant) blend = TargetBlend;
    }

    void ApplyCollision(DimensionMode mode)
    {
        int player = LayerMask.NameToLayer(playerLayer);
        int world = LayerMask.NameToLayer(world3DLayer);
        int flat = LayerMask.NameToLayer(flat2DLayer);
        if (player < 0 || world < 0 || flat < 0) return;
        bool is2D = mode == DimensionMode.Mode2D;
        Physics.IgnoreLayerCollision(player, world, is2D);
        Physics.IgnoreLayerCollision(player, flat, !is2D);
    }
}
