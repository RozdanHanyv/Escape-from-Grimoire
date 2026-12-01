using UnityEngine;

// A column that hangs under a moving platform and reaches down to a fixed height, so nothing can stand under a raised platform.
// The top of the column follows the underside of the body, and the bottom stays at bottomY, which should lie inside the floor so no gap shows, or at the bottom of the pit for a lift that rises over a pit.
// Put it on a child of the platform that holds a box collider and a renderer (the Block prefab does), and give it the same material as the body.
// It runs right after MovingPlatform, which has the earlier execution order, and syncs the colliders before the player moves in the same step.
[DefaultExecutionOrder(-49)]
public class PlatformColumn : MonoBehaviour
{
    [Tooltip("The block that is the body of the platform. The column hangs from its underside.")]
    [SerializeField] Transform body;
    [Tooltip("The world height of the bottom of the column. Use a height inside the floor, or the bottom of the pit.")]
    [SerializeField] float bottomY = 0.5f;

    /// <summary>Sets the body and the bottom from code, for a column that is built at run time.</summary>
    public void Configure(Transform bodyBlock, float bottomHeight)
    {
        body = bodyBlock;
        bottomY = bottomHeight;
        Apply();
    }

    void OnEnable() => Apply();

    void FixedUpdate()
    {
        Apply();
        // The platform synced its own colliders before this step. The column changed after that, so sync it as well.
        Physics.SyncTransforms();
    }

    void Apply()
    {
        if (body == null) return;
        float top = body.position.y - body.lossyScale.y * 0.5f;
        float height = Mathf.Max(top - bottomY, 0.01f);
        var scale = transform.localScale;
        transform.localScale = new Vector3(scale.x, height / Mathf.Max(Mathf.Abs(transform.parent != null ? transform.parent.lossyScale.y : 1f), 0.0001f), scale.z);
        var position = transform.position;
        transform.position = new Vector3(position.x, (top + bottomY) * 0.5f, position.z);
    }
}
