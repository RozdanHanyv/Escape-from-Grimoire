using System;
using UnityEngine;

// Puts the player back on the last checkpoint after a fall.
// The limit is measured from the respawn point and not from the world origin, so every level works without a number of its own.
// The start position of the player is the first respawn point, and a Checkpoint replaces it.
[RequireComponent(typeof(PlayerController))]
public class PlayerRespawn : MonoBehaviour
{
    /// <summary>Raised after the player was moved back, so the camera and any effects can follow.</summary>
    public static event Action<PlayerRespawn> Respawned;

    /// <summary>Raised at the start of a respawn, before the player is moved, so a sound or an effect can play at the place of the fall.</summary>
    public static event Action<PlayerRespawn> Died;

    [Tooltip("How many blocks below the respawn point the player may fall before the respawn.")]
    [SerializeField, Min(1f)] float fallLimit = 15f;

    PlayerController player;

    /// <summary>Position of the player's feet where the next respawn puts the player.</summary>
    public Vector3 RespawnPoint { get; private set; }

    void Awake()
    {
        player = GetComponent<PlayerController>();
        RespawnPoint = transform.position;
    }

    void FixedUpdate()
    {
        if (transform.position.y < RespawnPoint.y - fallLimit) Respawn();
    }

    public void SetCheckpoint(Vector3 position) => RespawnPoint = position;

    public void Respawn()
    {
        Died?.Invoke(this);
        player.Teleport(RespawnPoint);
        Respawned?.Invoke(this);
    }
}
