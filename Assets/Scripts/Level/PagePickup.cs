using UnityEngine;

// A grimoire page that the player collects by touching it. Its first child, the visual, turns and bobs a little so that it stands out.
// Only the child moves, because a turning trigger would change its reach.
// Keep it off the World3D and Flat2D layers (Default is fine), like a Checkpoint.
[RequireComponent(typeof(Collider))]
public class PagePickup : MonoBehaviour
{
    [SerializeField] float spinDegreesPerSecond = 90f;
    [SerializeField] float bobHeight = 0.15f;
    [SerializeField] float bobSpeed = 2f;

    Transform visual;
    Vector3 visualBase;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        if (transform.childCount == 0) return;
        visual = transform.GetChild(0);
        visualBase = visual.localPosition;
    }

    void Update()
    {
        if (visual == null) return;
        visual.Rotate(0f, spinDegreesPerSecond * Time.deltaTime, 0f, Space.Self);
        visual.localPosition = visualBase + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent<PlayerController>(out _)) return;
        if (LevelProgress.Instance != null && !LevelProgress.Instance.Collect()) return;
        gameObject.SetActive(false);
    }
}
