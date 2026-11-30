using UnityEngine;

// A trigger volume that makes the player respawn here. Keep it off the World3D and Flat2D layers (Default is fine).
// Those two are switched off for the player in one of the two views, and a collider on World3D below the Grid would
// also be projected into a solid wall by FlatColliderBuilder. A 2D level needs a volume that reaches the Z position of the player.
[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Where the feet of the player land after a respawn. The position of this object is used when it is empty.")]
    [SerializeField] Transform spawnPoint;

    public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position;

    // Reset covers a component added in the editor, Awake covers a collider that was added or swapped later.
    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Awake() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<PlayerRespawn>(out var respawn)) respawn.SetCheckpoint(SpawnPosition);
    }
}
