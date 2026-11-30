using UnityEngine;

// A trigger volume that makes the player respawn here. Put it on the Default layer, because the World3D and Flat2D layers
// are switched off for the player in one of the two views. A 2D level needs a volume that reaches the Z position of the player.
[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Where the feet of the player land after a respawn. The position of this object is used when it is empty.")]
    [SerializeField] Transform spawnPoint;

    public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<PlayerRespawn>(out var respawn)) respawn.SetCheckpoint(SpawnPosition);
    }
}
