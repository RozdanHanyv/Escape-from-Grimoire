using UnityEngine;

// Smoothly follows the target. Blends between a raised, tilted 3D view and a flat front-on 2D view.
public class CameraFollow : MonoBehaviour
{
    [SerializeField] Transform target;

    [Header("3D view")]
    [SerializeField] Vector3 offset3D = new Vector3(0f, 4f, -9f);
    [SerializeField] float pitch3D = 18f;

    [Header("2D view")]
    [SerializeField] Vector3 offset2D = new Vector3(0f, 1.5f, -12f);
    [SerializeField] float pitch2D = 0f;

    [Header("Smoothing")]
    [SerializeField] float followSmoothTime = 0.15f;
    [SerializeField] float modeBlendTime = 0.35f;

    float blend;       // 0 = 3D view, 1 = 2D view
    float blendVelocity;
    Vector3 followVelocity;

    public Transform Target { get => target; set => target = value; }

    void Start()
    {
        blend = DimensionManager.Mode == DimensionMode.Mode2D ? 1f : 0f;
        Snap();
    }

    public void Snap()
    {
        if (target == null) return;
        transform.SetPositionAndRotation(target.position + CurrentOffset(), Quaternion.Euler(CurrentPitch(), 0f, 0f));
        followVelocity = Vector3.zero;
    }

    void LateUpdate()
    {
        if (target == null) return;
        float targetBlend = DimensionManager.Mode == DimensionMode.Mode2D ? 1f : 0f;
        blend = Mathf.SmoothDamp(blend, targetBlend, ref blendVelocity, modeBlendTime);

        Vector3 desired = target.position + CurrentOffset();
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref followVelocity, followSmoothTime);
        transform.rotation = Quaternion.Euler(CurrentPitch(), 0f, 0f);
    }

    Vector3 CurrentOffset() => Vector3.Lerp(offset3D, offset2D, blend);
    float CurrentPitch() => Mathf.Lerp(pitch3D, pitch2D, blend);
}
