using UnityEngine;

// Sends the player back to the last checkpoint as soon as they touch it, without waiting for the fall limit of PlayerRespawn.
// Put it under a pit, so a fall ends right away. The player is found by its PlayerRespawn, so the tag does not matter.
// With limitDepthIn3D on, the zone only kills in 3D when the player is in the lane of the zone (depthIn3D blocks deep, centered on the trigger),
// so a player who steps to another lane walks past it. In 2D it kills in every lane, because the view is flat.
[RequireComponent(typeof(BoxCollider))]
public class DeathZone : MonoBehaviour
{
    [Tooltip("In 3D, kill only a player who overlaps the lane of this zone. In 2D it still kills at any depth.")]
    [SerializeField] bool limitDepthIn3D;
    [Tooltip("Depth in blocks of the lane in which the zone kills in 3D. It is centered on the trigger.")]
    [SerializeField] float depthIn3D = 1f;

    // The physics step of the last respawn that a lane limited zone caused. Enter and Stay can both fire for one overlap in the same step, and a second call must not respawn again.
    static float lastKillTime = -1f;

    /// <summary>True when the zone kills in 3D only in its own lane. A test hook.</summary>
    public bool LimitsDepthIn3D => limitDepthIn3D;

    BoxCollider box;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => lastKillTime = -1f;

    // Reset covers a component added in the editor, Awake covers a collider that was changed later.
    void Reset() => GetComponent<BoxCollider>().isTrigger = true;

    void Awake()
    {
        box = GetComponent<BoxCollider>();
        box.isTrigger = true;
    }

    void OnTriggerEnter(Collider other) => Touch(other);

    // A player who sidesteps into the lane while standing inside the long trigger must still die, so the zone also checks every physics step.
    void OnTriggerStay(Collider other)
    {
        if (limitDepthIn3D) Touch(other);
    }

    void Touch(Collider other)
    {
        var respawn = other.GetComponentInParent<PlayerRespawn>();
        if (respawn == null) return;
        // A pit zone only reacts to Enter, so it needs no guard and keeps its old behavior.
        if (limitDepthIn3D)
        {
            if (Mathf.Approximately(Time.fixedTime, lastKillTime) || !KillsAt(other.bounds)) return;
            lastKillTime = Time.fixedTime;
        }
        respawn.Respawn();
    }

    bool KillsAt(Bounds player)
    {
        if (!limitDepthIn3D || DimensionManager.Mode == DimensionMode.Mode2D) return true;
        float center = box.bounds.center.z;
        float half = depthIn3D * 0.5f;
        return player.max.z > center - half && player.min.z < center + half;
    }
}
