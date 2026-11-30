using UnityEngine;

// Kills the player on touch: they respawn at the last checkpoint reached, or at the scene start.
// The player is found by its PlayerController, so this works whether or not it is tagged Player.
[RequireComponent(typeof(BoxCollider))]
public class DeathZone : MonoBehaviour
{
    void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player != null) player.Respawn();
    }
}
