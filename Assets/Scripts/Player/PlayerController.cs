using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Block-world platformer movement on a CharacterController.
// The capsule is 2 blocks tall and stepOffset is tiny, so climbing a 1-block ledge needs a jump.
// 3D mode: WASD relative to the camera on the XZ plane. 2D mode: A/D only, Z locked.
// Movement runs in FixedUpdate with Time.fixedDeltaTime, so jump height and speed do not depend on the frame rate.
// The visual (and RenderPosition, used by the camera) is interpolated between the last two physics steps.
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
    [Tooltip("Layer of the level blocks used in 3D mode.")]
    [SerializeField] string world3DLayer = "World3D";

    [Header("Ground probe")]
    [Tooltip("How far below the feet a surface may be and still count as ground for jumping.")]
    [SerializeField, Min(0.01f)] float groundProbeDistance = 0.15f;

    [Header("Visual")]
    [SerializeField] Transform visual;
    [SerializeField] Animator animator;
    [SerializeField] Transform cameraTransform;

    // Test hooks: lets editor scripts drive the player without a keyboard.
    [NonSerialized] public bool useDebugInput;
    [NonSerialized] public Vector2 debugMove;
    [NonSerialized] public bool debugJump;

    /// <summary>Raised when the player leaves the ground with a jump.</summary>
    public static event Action<PlayerController> Jumped;

    /// <summary>Raised when the player touches the ground after at least LandAirSeconds in the air.</summary>
    public static event Action<PlayerController> Landed;

    /// <summary>Raised each StepLength blocks that the player walks on the ground.</summary>
    public static event Action<PlayerController> Stepped;

    /// <summary>The time in the air above which a touch of the ground counts as a landing. A jump onto a ledge of one block stays in the air longer than this, a bump of the ground does not.</summary>
    public const float LandAirSeconds = 0.2f;

    /// <summary>The distance that the player walks between two steps.</summary>
    public const float StepLength = 1.6f;

    /// <summary>True when the controller reports ground and a surface really sits below the feet (see ProbeGround).</summary>
    public bool IsGrounded { get; private set; }
    public Vector3 Velocity => velocity;

    /// <summary>Position between the last two physics steps. Follow this instead of transform.position for smooth motion.</summary>
    public Vector3 RenderPosition
    {
        get
        {
            float alpha = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            return Vector3.Lerp(previousPosition, currentPosition, alpha);
        }
    }

    static readonly int IsRunHash = Animator.StringToHash("isRun");
    static readonly int IsJumpHash = Animator.StringToHash("isJump");

    CharacterController controller;
    InputAction moveAction, jumpAction;
    Vector3 velocity;
    float lastGroundedTime = float.NegativeInfinity;
    float lastJumpPressTime = float.NegativeInfinity;
    float lockedZ;
    bool levelZKnown;
    float levelMinZ, levelMaxZ;
    float facing = 1f;
    float visualScale = 1f;
    Vector3 visualLocalPosition;
    Vector3 previousPosition, currentPosition;
    int flat2DLayerId = -1, world3DLayerId = -1;
    MovingPlatform platform;     // the platform the last move ended on, null on any other ground
    float platformHitTime = float.NegativeInfinity;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        flat2DLayerId = LayerMask.NameToLayer(flat2DLayer);
        world3DLayerId = LayerMask.NameToLayer(world3DLayer);
        if (flat2DLayerId < 0 || world3DLayerId < 0)
            Debug.LogWarning($"PlayerController: layer '{flat2DLayer}' or '{world3DLayer}' is missing, so the ground probe is off.", this);
        if (actions != null)
        {
            moveAction = actions.FindAction(moveActionPath);
            jumpAction = actions.FindAction(jumpActionPath);
        }
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (visual != null)
        {
            visualScale = Mathf.Abs(visual.localScale.y);
            visualLocalPosition = visual.localPosition;
        }
        lockedZ = transform.position.z;
        ResetInterpolation();
    }

    /// <summary>
    /// Forgets the previous physics position. Call it after moving the player from code (a respawn or a teleport),
    /// before DimensionCamera.Snap(), so the visual and the camera do not slide from the old spot.
    /// </summary>
    public void ResetInterpolation() => previousPosition = currentPosition = transform.position;

    /// <summary>Forgets a jump press that was waiting for the ground. The pause menu calls it, because the buffer counts game time and a stopped clock would keep it alive.</summary>
    public void ClearJumpBuffer() => lastJumpPressTime = float.NegativeInfinity;

    /// <summary>
    /// Moves the player to a position and clears its motion. A CharacterController ignores a direct change of the transform,
    /// so it is switched off for the move. In the 2D view the Z lock moves with the player, otherwise the next step pulls it back.
    /// </summary>
    public void Teleport(Vector3 position)
    {
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
        velocity = Vector3.zero;
        IsGrounded = false;
        lockedZ = position.z;
        lastGroundedTime = float.NegativeInfinity;
        lastJumpPressTime = float.NegativeInfinity;
        // A respawn after a long fall must not count the time of the fall as time in the air above the new floor.
        airSeconds = 0f;
        stepDistance = 0f;
        platform = null;
        ResetInterpolation();
    }

    void OnEnable()
    {
        moveAction?.Enable();
        jumpAction?.Enable();
        DimensionManager.Changed += OnDimensionChanged;
        DimensionManager.Validators.Add(CanEnterMode);
        ResetInterpolation();
    }

    void OnDisable()
    {
        DimensionManager.Changed -= OnDimensionChanged;
        DimensionManager.Validators.Remove(CanEnterMode);
        // LateUpdate stops while disabled, so put the visual back where the hierarchy expects it.
        if (visual != null) visual.localPosition = visualLocalPosition;
    }

    /// <summary>
    /// Refuses a switch that would leave the player's capsule inside a solid block of the new view.
    /// To 2D that is a projected block, i.e. a block in another Z layer that lines up with the player when seen from the front.
    /// To 3D it is a block that only the 3D view has, such as a DimensionGate. A normal block does not cause it, because the
    /// projected copy of it would have stopped the player in 2D already. A collider that FlatColliderBuilder skips can cause it too,
    /// such as a box that was inactive at the start, a collider that is not a box, or one outside the Grid. The refusal is the safe answer there.
    /// </summary>
    public bool CanEnterMode(DimensionMode target)
    {
        // To 2D the player is first moved into the Z range of the level, so the check looks at the capsule where it will be.
        float z = target == DimensionMode.Mode2D ? ClampedZ(transform.position.z) : transform.position.z;
        return !OverlapsLayer(target == DimensionMode.Mode2D ? flat2DLayer : world3DLayer, z);
    }

    /// <summary>
    /// CharacterController.isGrounded can be true for a frame while the capsule scrapes along a wall or a collider edge,
    /// which would allow a jump in mid air. This casts a slightly narrower sphere down from the feet against the
    /// colliders of the current mode. Only the World3D layer (3D) and the Flat2D layer (2D) count as ground, so a
    /// collider on another layer needs this to be extended. The surface normal is not tested, because the level is made
    /// of blocks and CharacterController already enforces its slope limit while moving.
    /// </summary>
    bool ProbeGround(out RaycastHit ground)
    {
        ground = default;
        int layer = DimensionManager.Mode == DimensionMode.Mode2D ? flat2DLayerId : world3DLayerId;
        if (layer < 0) return true;
        float radius = controller.radius * 0.9f;
        Vector3 origin = transform.TransformPoint(controller.center) + Vector3.down * (controller.height * 0.5f - controller.radius);
        float distance = controller.skinWidth + groundProbeDistance + (controller.radius - radius);
        return Physics.SphereCast(origin, radius, Vector3.down, out ground, distance, 1 << layer, QueryTriggerInteraction.Ignore);
    }

    bool OverlapsLayer(string layerName, float z)
    {
        int layer = LayerMask.NameToLayer(layerName);
        if (layer < 0) return false;
        // Shrink slightly so resting on the floor or touching a wall doesn't count as overlap.
        const float shrink = 0.05f;
        float radius = controller.radius - shrink;
        Vector3 center = transform.TransformPoint(controller.center);
        center.z = z;
        float half = Mathf.Max(controller.height * 0.5f - controller.radius - shrink, 0f);
        Vector3 bottom = center - Vector3.up * half;
        Vector3 top = center + Vector3.up * half;
        return Physics.CheckCapsule(bottom, top, radius, 1 << layer, QueryTriggerInteraction.Ignore);
    }

    void OnDimensionChanged(DimensionMode mode)
    {
        if (mode == DimensionMode.Mode2D)
        {
            ClampToLevelZ();
            lockedZ = transform.position.z;
        }
        else SnapToSolidLane();
    }

    /// <summary>
    /// When the view goes to 2D, pulls a player who is outside the Z range of the level back to the edge of it.
    /// The 2D floor reaches every Z, so a player who stepped off the edge of the lanes in 3D, jumped and switched in the air
    /// would keep that Z and walk in a strip where a DimensionGate, which covers only the lanes, does not stand.
    /// A player whose center is inside the range keeps the Z they have. A player who is moved is moved before the switch is
    /// checked (see CanEnterMode), so the capsule is never put inside a gate by the clamp.
    /// </summary>
    void ClampToLevelZ()
    {
        Vector3 pos = transform.position;
        float z = ClampedZ(pos.z);
        if (Mathf.Approximately(z, pos.z)) return;

        controller.enabled = false;
        transform.position = new Vector3(pos.x, pos.y, z);
        controller.enabled = true;
        ResetInterpolation();
    }

    /// <summary>
    /// The Z of a player after the clamp. The range is taken from the solid World3D colliders once, because the layout of a level
    /// does not change while it is played, and it is read again while no collider has been found. Only a switch clamps, so a scene
    /// that starts in 2D keeps the Z it starts with.
    /// </summary>
    float ClampedZ(float z)
    {
        if (world3DLayerId < 0) return z;
        if (!levelZKnown)
        {
            levelMinZ = float.PositiveInfinity;
            levelMaxZ = float.NegativeInfinity;
            foreach (var collider in FindObjectsByType<Collider>(FindObjectsInactive.Exclude))
            {
                if (collider.gameObject.layer != world3DLayerId || collider.isTrigger || !collider.enabled) continue;
                levelMinZ = Mathf.Min(levelMinZ, collider.bounds.min.z);
                levelMaxZ = Mathf.Max(levelMaxZ, collider.bounds.max.z);
            }
            levelZKnown = levelMinZ <= levelMaxZ;
        }
        return levelZKnown ? Mathf.Clamp(z, levelMinZ, levelMaxZ) : z;
    }

    /// <summary>
    /// When the view goes back to 3D, moves the player along Z onto the block that held them up in 2D, or the one they
    /// are falling onto. Without it the player keeps the Z they entered 2D with and falls whenever the floor they walked
    /// on in 2D belongs to another lane, so a puzzle would depend on picking the right lane before the switch.
    /// The nearest lane wins when several blocks share the same top, and the player stays put when their own lane has one.
    /// </summary>
    void SnapToSolidLane()
    {
        if (world3DLayerId < 0) return;

        Vector3 pos = transform.position;
        float feet = pos.y + controller.center.y - controller.height * 0.5f;
        // A thin slab just above the feet, long enough along Z to cover every lane, swept down.
        var halfExtents = new Vector3(controller.radius * 0.9f, 0.05f, 500f);
        var origin = new Vector3(pos.x, feet + 0.15f, pos.z);
        RaycastHit[] hits = Physics.BoxCastAll(origin, halfExtents, Vector3.down, Quaternion.identity,
            200f, 1 << world3DLayerId, QueryTriggerInteraction.Ignore);

        // The highest top below the player is the floor they had, or will land on, in 2D.
        float top = float.PositiveInfinity;
        foreach (var hit in hits)
            if (hit.distance > 0f && hit.distance < top) top = hit.distance;
        if (float.IsPositiveInfinity(top)) return; // Nothing below in any lane, so the player falls in 2D as well.

        float targetZ = pos.z, bestDelta = float.PositiveInfinity;
        foreach (var hit in hits)
        {
            if (hit.distance <= 0f || hit.distance > top + 0.05f) continue;
            Bounds b = hit.collider.bounds;
            if (pos.z >= b.min.z - controller.radius && pos.z <= b.max.z + controller.radius) return;
            float delta = Mathf.Abs(b.center.z - pos.z);
            if (delta < bestDelta) { bestDelta = delta; targetZ = b.center.z; }
        }

        controller.enabled = false;
        transform.position = new Vector3(pos.x, pos.y, targetZ);
        controller.enabled = true;
        lockedZ = targetZ;
        ResetInterpolation();
    }

    void Update()
    {
        // The jump press is an edge that only exists for one frame, so it is read here and consumed by FixedUpdate.
        bool frozen = DimensionManager.IsTransitioning;
        // A press while the clock is stopped (pause or the end screen) would be remembered, and the player would jump as soon as the game goes on.
        if (ReadJumpPressed() && !frozen && Time.timeScale > 0f) lastJumpPressTime = Time.time;

        UpdateVisual(frozen ? 0f : ReadMove().x);
    }

    void LateUpdate()
    {
        if (visual == null) return;
        // Draw the visual between the last two physics steps. Everything else in the hierarchy stays on the physics position.
        visual.position = transform.TransformPoint(visualLocalPosition) + (RenderPosition - currentPosition);
    }

    // The distance walked on the ground since the last step. It starts again after a jump or a fall, so a landing does not step at once.
    float stepDistance;
    float airSeconds;

    // The distance is the real movement of the step without the carry of a platform, so pressing into a wall or standing on a lift makes no steps.
    void CountSteps(Vector3 moved)
    {
        if (!IsGrounded)
        {
            stepDistance = 0f;
            return;
        }
        stepDistance += new Vector2(moved.x, moved.z).magnitude;
        if (stepDistance < StepLength) return;
        stepDistance -= StepLength;
        Stepped?.Invoke(this);
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        bool is2D = DimensionManager.Mode == DimensionMode.Mode2D;

        // Freeze player input while the camera switches perspective; gravity keeps running.
        bool frozen = DimensionManager.IsTransitioning;
        Vector2 input = frozen ? Vector2.zero : ReadMove();
        RaycastHit ground = default;
        IsGrounded = controller.isGrounded && ProbeGround(out ground);
        // A platform that rises into the capsule lifts the player without a ground hit from Move, so the hit callback alone can lose the carry for a while.
        // The probe sees the platform below the feet in every step, so it also keeps the carry going.
        // The stamp is one step old, as it is when the hit callback sets it at the end of Move, so the carry stops one step after the player leaves.
        if (IsGrounded && ground.collider != null && ground.collider.GetComponentInParent<MovingPlatform>() is MovingPlatform below)
        {
            platform = below;
            platformHitTime = Time.time - dt;
        }
        if (IsGrounded) lastGroundedTime = Time.time;
        if (IsGrounded)
        {
            if (airSeconds >= LandAirSeconds) Landed?.Invoke(this);
            airSeconds = 0f;
        }
        else airSeconds += dt;

        // Horizontal
        Vector3 wish = is2D ? new Vector3(input.x, 0f, 0f) : CameraRelative(input);
        if (wish.sqrMagnitude > 1f) wish.Normalize();
        Vector3 horizontal = Vector3.MoveTowards(new Vector3(velocity.x, 0f, velocity.z), wish * moveSpeed, acceleration * dt);
        velocity.x = horizontal.x;
        velocity.z = is2D ? 0f : horizontal.z;

        // Vertical
        if (IsGrounded && velocity.y < 0f) velocity.y = -2f;
        bool canJump = Time.time - lastGroundedTime <= coyoteTime;
        bool wantsJump = Time.time - lastJumpPressTime <= jumpBuffer;
        if (canJump && wantsJump)
        {
            velocity.y = Mathf.Sqrt(2f * gravity * jumpHeight);
            Jumped?.Invoke(this);
            lastJumpPressTime = float.NegativeInfinity;
            lastGroundedTime = float.NegativeInfinity;
        }
        velocity.y = Mathf.Max(velocity.y - gravity * dt, -maxFallSpeed);

        Vector3 delta = velocity * dt;
        // A platform moves on its own, so the player that stood on it during the last step moves along with it.
        Vector3 carried = Vector3.zero;
        if (platform != null && Time.time - platformHitTime <= dt * 1.5f) delta += carried = platform.Delta;
        else platform = null;
        if (is2D) delta.z = lockedZ - transform.position.z;
        Vector3 before = transform.position;
        CollisionFlags flags = controller.Move(delta);
        CountSteps(transform.position - before - carried);
        if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;

        previousPosition = currentPosition;
        currentPosition = transform.position;
    }

    // Called by the CharacterController for every surface it touches during Move. A surface that faces up and belongs to a platform is the ground.
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.normal.y < 0.5f) return;
        platform = hit.collider.GetComponentInParent<MovingPlatform>();
        platformHitTime = Time.time;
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
