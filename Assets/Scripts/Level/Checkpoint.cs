using System;
using UnityEngine;

// Trigger that saves the player's progress. The last checkpoint touched (by Order) is where the
// player comes back after touching a DeathZone. Reloading the scene clears it, because the
// active checkpoint is destroyed with the old scene.
[RequireComponent(typeof(BoxCollider))]
public class Checkpoint : MonoBehaviour
{
    /// <summary>The checkpoint the player will respawn at, or null before the first one.</summary>
    public static Checkpoint Active { get; private set; }

    /// <summary>Raised when a checkpoint becomes the active one.</summary>
    public static event Action<Checkpoint> Activated;

    [Tooltip("Higher numbers win: touching an earlier checkpoint after a later one changes nothing.")]
    [SerializeField] int order;
    [Tooltip("Where the player reappears (feet position). Leave empty to use this object's position.")]
    [SerializeField] Transform spawnPoint;
    [Tooltip("Optional renderer that is recoloured when the checkpoint is reached.")]
    [SerializeField] Renderer flag;
    [SerializeField] Color inactiveColor = new Color(0.8f, 0.25f, 0.2f);
    [SerializeField] Color activeColor = new Color(0.25f, 0.85f, 0.35f);

    public int Order => order;
    public bool IsActive => Active == this;
    public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position;

    void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void Start()
    {
        SetFlagColor(IsActive ? activeColor : inactiveColor);
    }

    void OnDestroy()
    {
        if (Active == this) Active = null;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerController>() == null) return;
        if (Active == this) return;
        if (Active != null && Active.order >= order) return;

        if (Active != null) Active.SetFlagColor(Active.inactiveColor);
        Active = this;
        SetFlagColor(activeColor);
        Activated?.Invoke(this);
    }

    void SetFlagColor(Color color)
    {
        if (flag == null) return;
        var block = new MaterialPropertyBlock();
        flag.GetPropertyBlock(block);
        block.SetColor("_BaseColor", color); // URP Lit
        block.SetColor("_Color", color);     // Built-in fallback
        flag.SetPropertyBlock(block);
    }
}
