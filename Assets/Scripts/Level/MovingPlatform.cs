using UnityEngine;

// A block that slides between its start and start + travel, and carries the player that stands on it, in both views.
// Put a child with a BoxCollider on the World3D layer and a cube mesh below it. That collider is the platform in 3D.
// The platform builds its own Flat2D collider from that box at start, so it is solid in 2D as well and moves with the block.
// Keep it outside the Grid. FlatColliderBuilder only projects the colliders below the Grid at start, and a moving block would leave its copy behind.
// The platform moves in FixedUpdate before the player (see DefaultExecutionOrder) and the player reads Delta in its own FixedUpdate. Delta is the move of the last step.
// The Block child may be scaled but should not be rotated around X or Y, because its 2D copy is long along the local Z axis of the Block.
[DefaultExecutionOrder(-50)]
public class MovingPlatform : MonoBehaviour
{
    [Tooltip("Where the platform ends up, relative to where it starts. Keep Z at 0 for a platform that is used in 2D.")]
    [SerializeField] Vector3 travel = new Vector3(3f, 0f, 0f);
    [SerializeField, Min(0.01f)] float speed = 2f;
    [Tooltip("Seconds to wait at each end.")]
    [SerializeField, Min(0f)] float pause = 0.5f;
    [SerializeField] string world3DLayer = "World3D";
    [SerializeField] string flat2DLayer = "Flat2D";
    [Tooltip("Length of the 2D collider along Z, like the depth of FlatColliderBuilder.")]
    [SerializeField, Min(1f)] float flatDepth = 1000f;

    Vector3 start;
    float progress;        // 0 at the start, 1 at the end
    float direction = 1f;
    float waitUntil;

    /// <summary>How far the platform moved in the last physics step.</summary>
    public Vector3 Delta { get; private set; }

    /// <summary>Sets the move from code, for a platform that is built at run time. Call it before the platform starts.</summary>
    public void Configure(Vector3 travelOffset, float moveSpeed, float pauseSeconds)
    {
        travel = travelOffset;
        speed = Mathf.Max(moveSpeed, 0.01f);
        pause = Mathf.Max(pauseSeconds, 0f);
    }

    void Awake() => BuildFlatCollider();

    // The start is read when the platform is enabled, so a platform that was moved after Awake (placed by code or reset by a level) starts from where it stands.
    void OnEnable()
    {
        start = transform.position - travel * progress;
        Delta = Vector3.zero;
    }

    // A disabled platform stops moving, and a player on it must not keep sliding with the last step.
    void OnDisable() => Delta = Vector3.zero;

    void BuildFlatCollider()
    {
        int source = LayerMask.NameToLayer(world3DLayer);
        int flat = LayerMask.NameToLayer(flat2DLayer);
        if (source < 0 || flat < 0)
        {
            Debug.LogWarning($"MovingPlatform: layer '{world3DLayer}' or '{flat2DLayer}' is missing, so the platform has no 2D collider.", this);
            return;
        }
        foreach (var box in GetComponentsInChildren<BoxCollider>())
        {
            if (box.gameObject.layer != source) continue;
            // The copy sits below the box and follows it, so a moved or scaled platform root is not a problem.
            var copy = new GameObject("Flat2D collider") { layer = flat };
            copy.transform.SetParent(box.transform, false);
            var flatBox = copy.AddComponent<BoxCollider>();
            flatBox.center = box.center;
            // The parent scale applies to the copy, so the depth is divided by the Z scale to stay flatDepth long in the world.
            float zScale = Mathf.Max(Mathf.Abs(box.transform.lossyScale.z), 0.0001f);
            flatBox.size = new Vector3(box.size.x, box.size.y, flatDepth / zScale);
        }
    }

    void FixedUpdate()
    {
        Vector3 before = transform.position;
        if (Time.time >= waitUntil)
        {
            float length = travel.magnitude;
            if (length > 0.0001f)
            {
                progress += direction * speed * Time.fixedDeltaTime / length;
                if (progress >= 1f || progress <= 0f)
                {
                    progress = Mathf.Clamp01(progress);
                    direction = -direction;
                    waitUntil = Time.time + pause;
                }
            }
        }
        transform.position = start + travel * progress;
        // Colliders that moved by their transform are only synced after the fixed updates, and the player moves in this step, so sync them now.
        Physics.SyncTransforms();
        Delta = transform.position - before;
    }
}
