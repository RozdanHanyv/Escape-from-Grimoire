using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Block-world platformer movement on a CharacterController.
// The capsule is 2 blocks tall and stepOffset is tiny, so climbing a 1-block ledge needs a jump.
// 3D mode: WASD relative to the camera on the XZ plane. 2D mode: A/D only, Z locked.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] InputActionAsset actions;
    [SerializeField] string moveActionPath = "Player/Move";
    [SerializeField] string jumpActionPath = "Player/Jump";

    [Header("Movement")]
    [SerializeField] float moveSpeed = 5f;
    [SerializeField] float acceleration = 40f;

    [Header("Jump")]
    [Tooltip("Apex height in blocks. Must be above 1 to climb a 1-block ledge and below 2 to block 2-block walls.")]
    [SerializeField] float jumpHeight = 1.4f;
    [SerializeField] float gravity = 25f;
    [SerializeField] float maxFallSpeed = 30f;
    [SerializeField] float coyoteTime = 0.1f;
    [SerializeField] float jumpBuffer = 0.1f;

    [Header("Dimension")]
    [Tooltip("Layer of the projected colliders used in 2D mode.")]
    [SerializeField] string flat2DLayer = "Flat2D";
    [Tooltip("Layer of the real 3D blocks; used to find a lane to stand on when leaving 2D.")]
    [SerializeField] string world3DLayer = "World3D";

    [Header("Visual")]
    [SerializeField] Transform visual;
    [SerializeField] Animator animator;
    [SerializeField] Transform cameraTransform;

    // Test hooks: lets editor scripts drive the player without a keyboard.
    [NonSerialized] public bool useDebugInput;
    [NonSerialized] public Vector2 debugMove;
    [NonSerialized] public bool debugJump;

    public bool IsGrounded => controller.isGrounded;
    public Vector3 Velocity => velocity;

    /// <summary>Where the player stood when the scene started; used when no checkpoint is active.</summary>
    public Vector3 SpawnPosition => spawnPosition;

    /// <summary>Raised after the player has been moved back to a checkpoint or the start.</summary>
    public static event Action Respawned;

    static readonly int IsRunHash = Animator.StringToHash("isRun");
    static readonly int IsJumpHash = Animator.StringToHash("isJump");

    CharacterController controller;
    InputAction moveAction, jumpAction;
    Vector3 velocity;
    float lastGroundedTime = float.NegativeInfinity;
    float lastJumpPressTime = float.NegativeInfinity;
    float lockedZ;
    float facing = 1f;
    float visualScale = 1f;
    Vector3 spawnPosition;
    bool respawnRequested;

    [Header("Debug")]
    [Tooltip("Logs every jump and the highest point it reached, to track down wall-climbing bugs.")]
    [SerializeField] bool logJumps = true;
    string lastGroundName = "-";
    float jumpStartFeet, jumpPeakFeet;
    bool trackingJump;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (actions != null)
        {
            moveAction = actions.FindAction(moveActionPath);
            jumpAction = actions.FindAction(jumpActionPath);
        }
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (visual != null) visualScale = Mathf.Abs(visual.localScale.y);
        lockedZ = transform.position.z;
        spawnPosition = transform.position;
    }

    void OnEnable()
    {
        moveAction?.Enable();
        jumpAction?.Enable();
        DimensionManager.Changed += OnDimensionChanged;
        DimensionManager.Validators.Add(CanEnterMode);
    }

    void OnDisable()
    {
        DimensionManager.Changed -= OnDimensionChanged;
        DimensionManager.Validators.Remove(CanEnterMode);
    }

    /// <summary>
    /// Refuses switching to 2D when the player's capsule would overlap a projected block,
    /// i.e. a block in another Z layer that lines up with the player when seen from the front.
    /// </summary>
    public bool CanEnterMode(DimensionMode target)
    {
        if (target != DimensionMode.Mode2D) return true;
        return !OverlapsLayer(flat2DLayer);
    }

    bool OverlapsLayer(string layerName)
    {
        int layer = LayerMask.NameToLayer(layerName);
        if (layer < 0) return false;
        // Shrink slightly so resting on the floor or touching a wall doesn't count as overlap.
        const float shrink = 0.05f;
        float radius = controller.radius - shrink;
        Vector3 center = transform.TransformPoint(controller.center);
        float half = Mathf.Max(controller.height * 0.5f - controller.radius - shrink, 0f);
        Vector3 bottom = center - Vector3.up * half;
        Vector3 top = center + Vector3.up * half;
        return Physics.CheckCapsule(bottom, top, radius, 1 << layer, QueryTriggerInteraction.Ignore);
    }

    /// <summary>
    /// controller.isGrounded also turns true when the capsule brushes the seam between two stacked
    /// blocks of a wall, which let the player jump again mid-air and climb 2-block walls. This only
    /// passes when there is real floor under the feet.
    /// </summary>
    bool CheckGrounded()
    {
        if (!controller.isGrounded) return false;
        string layerName = DimensionManager.Mode == DimensionMode.Mode2D ? flat2DLayer : world3DLayer;
        int layer = LayerMask.NameToLayer(layerName);
        if (layer < 0) return true;

        // Slightly thinner than the capsule so a wall beside the player is never hit.
        float r = controller.radius * 0.9f;
        Vector3 bottomSphere = transform.position
            + Vector3.up * (controller.center.y - controller.height * 0.5f + controller.radius);
        float distance = controller.radius - r + controller.skinWidth + 0.1f;
        bool hit = Physics.SphereCast(bottomSphere, r, Vector3.down, out RaycastHit info, distance,
            1 << layer, QueryTriggerInteraction.Ignore);
        lastGroundName = hit ? info.collider.name : "-";
        return hit;
    }

    float FeetY => transform.position.y + controller.center.y - controller.height * 0.5f;

    void OnDimensionChanged(DimensionMode mode)
    {
        if (mode == DimensionMode.Mode2D) lockedZ = transform.position.z;
        else SnapToSolidLane();
    }

    /// <summary>
    /// When going back to 3D, moves the player along Z onto the real block that held them up in 2D
    /// (or the one they are falling onto), so it does not matter which lane they entered 2D from.
    /// The nearest lane wins when several blocks share the same top; the player stays put when the
    /// lane they are already in has that block.
    /// </summary>
    void SnapToSolidLane()
    {
        int layer = LayerMask.NameToLayer(world3DLayer);
        if (layer < 0) return;

        Vector3 pos = transform.position;
        float feet = pos.y + controller.center.y - controller.height * 0.5f;
        // Thin slab just above the feet, long enough along Z to cover every lane, swept downwards.
        var halfExtents = new Vector3(controller.radius * 0.9f, 0.05f, 500f);
        var origin = new Vector3(pos.x, feet + 0.15f, pos.z);
        RaycastHit[] hits = Physics.BoxCastAll(origin, halfExtents, Vector3.down, Quaternion.identity,
            200f, 1 << layer, QueryTriggerInteraction.Ignore);

        // The highest top below the player is the floor they had (or will land on) in 2D.
        float top = float.PositiveInfinity;
        foreach (var hit in hits)
            if (hit.distance > 0f && hit.distance < top) top = hit.distance;
        if (float.IsPositiveInfinity(top)) return; // nothing below in any lane: falling in 2D too

        float targetZ = pos.z, bestDelta = float.PositiveInfinity;
        foreach (var hit in hits)
        {
            if (hit.distance <= 0f || hit.distance > top + 0.05f) continue;
            Bounds b = hit.collider.bounds;
            if (pos.z >= b.min.z - controller.radius && pos.z <= b.max.z + controller.radius) return; // already on it
            float delta = Mathf.Abs(b.center.z - pos.z);
            if (delta < bestDelta) { bestDelta = delta; targetZ = b.center.z; }
        }

        controller.enabled = false;
        transform.position = new Vector3(pos.x, pos.y, targetZ);
        controller.enabled = true;
        lockedZ = targetZ;
    }

    /// <summary>
    /// Sends the player back to the active checkpoint (or the scene start) in 3D mode.
    /// Runs at the start of the next Update, so it is safe to call from trigger callbacks.
    /// </summary>
    public void Respawn() => respawnRequested = true;

    /// <summary>Moves the player to a position and clears its velocity and jump timers.</summary>
    public void Teleport(Vector3 position)
    {
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
        velocity = Vector3.zero;
        lockedZ = position.z;
        lastGroundedTime = float.NegativeInfinity;
        lastJumpPressTime = float.NegativeInfinity;
    }

    void DoRespawn()
    {
        Vector3 target = Checkpoint.Active != null ? Checkpoint.Active.SpawnPosition : spawnPosition;
        // Checkpoints sit on floors that are real in 3D, so always come back in 3D.
        if (DimensionManager.Instance != null) DimensionManager.Instance.SetMode(DimensionMode.Mode3D, instant: true);
        Teleport(target);
        if (cameraTransform != null && cameraTransform.TryGetComponent(out DimensionCamera follow)) follow.Snap();
        Respawned?.Invoke();
    }

    void Update()
    {
        if (respawnRequested)
        {
            respawnRequested = false;
            DoRespawn();
            return;
        }

        float dt = Time.deltaTime;
        bool is2D = DimensionManager.Mode == DimensionMode.Mode2D;

        // Freeze player input while the camera switches perspective; gravity keeps running.
        bool frozen = DimensionManager.IsTransitioning;
        Vector2 input = frozen ? Vector2.zero : ReadMove();
        if (ReadJumpPressed() && !frozen) lastJumpPressTime = Time.time;
        if (CheckGrounded()) lastGroundedTime = Time.time;

        // Horizontal
        Vector3 wish = is2D ? new Vector3(input.x, 0f, 0f) : CameraRelative(input);
        if (wish.sqrMagnitude > 1f) wish.Normalize();
        Vector3 horizontal = Vector3.MoveTowards(new Vector3(velocity.x, 0f, velocity.z), wish * moveSpeed, acceleration * dt);
        velocity.x = horizontal.x;
        velocity.z = is2D ? 0f : horizontal.z;

        // Vertical
        if (controller.isGrounded && velocity.y < 0f) velocity.y = -2f;
        bool canJump = Time.time - lastGroundedTime <= coyoteTime;
        bool wantsJump = Time.time - lastJumpPressTime <= jumpBuffer;
        if (canJump && wantsJump)
        {
            velocity.y = Mathf.Sqrt(2f * gravity * jumpHeight);
            lastJumpPressTime = float.NegativeInfinity;
            lastGroundedTime = float.NegativeInfinity;
            if (logJumps)
            {
                if (trackingJump)
                    Debug.Log($"[Jump] JUMP AGAIN before landing: feet y={FeetY:F2} (previous jump started at {jumpStartFeet:F2})", this);
                Debug.Log($"[Jump] start feet y={FeetY:F2} x={transform.position.x:F2} z={transform.position.z:F2} " +
                          $"mode={DimensionManager.Mode} isGrounded={controller.isGrounded} standingOn={lastGroundName}", this);
                trackingJump = true;
                jumpStartFeet = jumpPeakFeet = FeetY;
            }
        }
        velocity.y = Mathf.Max(velocity.y - gravity * dt, -maxFallSpeed);

        Vector3 delta = velocity * dt;
        if (is2D) delta.z = lockedZ - transform.position.z;
        CollisionFlags flags = controller.Move(delta);
        if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;

        if (logJumps && trackingJump)
        {
            jumpPeakFeet = Mathf.Max(jumpPeakFeet, FeetY);
            if (controller.isGrounded && velocity.y <= 0f)
            {
                trackingJump = false;
                Debug.Log($"[Jump] landed feet y={FeetY:F2}: rose {jumpPeakFeet - jumpStartFeet:F2}, " +
                          $"net {FeetY - jumpStartFeet:F2} (flags={flags}, groundCheck={CheckGrounded()} on {lastGroundName})", this);
            }
        }

        UpdateVisual(input.x);
    }

    Vector2 ReadMove()
    {
        if (useDebugInput) return debugMove;
        return moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
    }

    bool ReadJumpPressed()
    {
        if (useDebugInput)
        {
            bool pressed = debugJump;
            debugJump = false;
            return pressed;
        }
        return jumpAction != null && jumpAction.WasPressedThisFrame();
    }

    Vector3 CameraRelative(Vector2 input)
    {
        Vector3 forward = cameraTransform != null
            ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up)
            : Vector3.forward;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        return right * input.x + forward * input.y;
    }

    void UpdateVisual(float inputX)
    {
        if (visual != null)
        {
            if (inputX > 0.01f) facing = 1f;
            else if (inputX < -0.01f) facing = -1f;
            visual.localScale = new Vector3(facing * visualScale, visualScale, visualScale);
        }

        if (animator != null)
        {
            bool airborne = Time.time - lastGroundedTime > 0.05f;
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            animator.SetBool(IsJumpHash, airborne);
            animator.SetBool(IsRunHash, !airborne && speed > 0.1f);
        }
    }
}
