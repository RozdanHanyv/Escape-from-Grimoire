using UnityEngine;

// Sends the player back to the last checkpoint as soon as they touch it, without waiting for the fall limit of PlayerRespawn.
// Put it under a pit, so a fall ends right away. The player is found by its PlayerRespawn, so the tag does not matter.
[RequireComponent(typeof(BoxCollider))]
public class DeathZone : MonoBehaviour
{
    // Reset covers a component added in the editor, Awake covers a collider that was changed later.
    void Reset() => GetComponent<BoxCollider>().isTrigger = true;

    void Awake() => GetComponent<BoxCollider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        var respawn = other.GetComponentInParent<PlayerRespawn>();
        if (respawn != null) respawn.Respawn();
    }
}
