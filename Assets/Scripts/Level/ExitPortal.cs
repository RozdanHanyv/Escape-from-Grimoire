using UnityEngine;

// The way out of the level. The level is complete when the player touches it with every page.
// Keep it off the World3D and Flat2D layers (Default is fine), like a Checkpoint.
[RequireComponent(typeof(Collider))]
public class ExitPortal : MonoBehaviour
{
    [Tooltip("When on, the exit stays closed until every page of the level is collected.")]
    [SerializeField] bool requireAllPages = true;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Awake() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent<PlayerController>(out _)) return;
        if (LevelProgress.Instance != null) LevelProgress.Instance.TryComplete(requireAllPages);
    }
}
