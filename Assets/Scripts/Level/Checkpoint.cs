using System;
using UnityEngine;

// A trigger volume that makes the player respawn here. Keep it off the World3D and Flat2D layers (Default is fine).
// Those two are switched off for the player in one of the two views, and a collider on World3D below the Grid would
// also be projected into a solid wall by FlatColliderBuilder. A 2D level needs a volume that reaches the Z position of the player.
[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Where the feet of the player land after a respawn. The position of this object is used when it is empty.")]
    [SerializeField] Transform spawnPoint;

    /// <summary>Raised when the player reaches a checkpoint whose place differs from the current respawn point. Touching the current one again raises nothing.</summary>
    public static event Action<Checkpoint> Reached;

    public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position;

    // Reset covers a component added in the editor, Awake covers a collider that was added or swapped later.
    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Awake() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<PlayerRespawn>(out var respawn)) Touch(respawn);
    }

    /// <summary>Makes this checkpoint the respawn point of the player. It raises Reached only when the respawn point changes. A test calls it directly.</summary>
    public void Touch(PlayerRespawn respawn)
    {
        bool isNew = respawn.RespawnPoint != SpawnPosition;
        respawn.SetCheckpoint(SpawnPosition);
        if (isNew) Reached?.Invoke(this);
    }
}
