using UnityEngine;

// A grimoire page that the player collects by touching it. It turns and bobs a little so that it stands out.
// Keep it off the World3D and Flat2D layers (Default is fine), like a Checkpoint.
[RequireComponent(typeof(Collider))]
public class PagePickup : MonoBehaviour
{
    [SerializeField] float spinDegreesPerSecond = 90f;
    [SerializeField] float bobHeight = 0.15f;
    [SerializeField] float bobSpeed = 2f;

    Vector3 basePosition;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        basePosition = transform.position;
    }

    void Update()
    {
        transform.Rotate(0f, spinDegreesPerSecond * Time.deltaTime, 0f, Space.World);
        transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent<PlayerController>(out _)) return;
        if (LevelProgress.Instance != null) LevelProgress.Instance.Collect();
        gameObject.SetActive(false);
    }
}
