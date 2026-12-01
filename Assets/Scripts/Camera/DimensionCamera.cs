using UnityEngine;

// Follows the target and animates between:
//   3D: perspective, raised and pitched down, yaw locked to 0 (one-point perspective)
//   2D: orthographic, straight-on front view
// The transition is driven by DimensionManager.Blend2D. During it the projection matrix
// is blended from perspective to orthographic so the depth convergence fades out smoothly.
[RequireComponent(typeof(Camera))]
public class DimensionCamera : MonoBehaviour
{
    [SerializeField] Transform target;

    [Header("3D: one-point perspective")]
    [SerializeField] Vector3 offset3D = new Vector3(0f, 5f, -10f);
    [SerializeField, Range(0f, 89f)] float pitch3D = 20f;
    [SerializeField, Range(1f, 120f)] float fieldOfView = 40f;

    [Header("2D: orthographic")]
    [SerializeField] Vector3 offset2D = new Vector3(0f, 1.5f, -20f);
    [SerializeField, Min(0.1f)] float orthographicSize = 6f;

    [Header("Follow")]
    [SerializeField] float followSmoothTime = 0.15f;

    [Header("Refused switch")]
    [Tooltip("Sideways shake in blocks when a switch to 2D is refused. Zero turns the shake off.")]
    [SerializeField, Min(0f)] float blockedShakeAmplitude = 0.25f;
    [SerializeField, Min(0.01f)] float blockedShakeDuration = 0.3f;
    [Tooltip("Back and forth swings in one second.")]
    [SerializeField, Min(1f)] float blockedShakeFrequency = 8f;

    Camera cam;
    Vector3 focus;            // smoothed target position the offsets are applied to
    Vector3 focusVelocity;
    bool customProjection;
    float shakeStart = float.NegativeInfinity;

    public Transform Target { get => target; set => target = value; }

    // A player moves in FixedUpdate, so follow its interpolated position to avoid stepping at the physics rate.
    Vector3 TargetPosition =>
        target.TryGetComponent<PlayerController>(out var player) ? player.RenderPosition : target.position;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Start() => Snap();

    void OnEnable()
    {
        PlayerRespawn.Respawned += OnRespawned;
        DimensionManager.ToggleBlocked += OnToggleBlocked;
    }

    void OnRespawned(PlayerRespawn respawned)
    {
        if (target != null && respawned.transform == target) Snap();
    }

    // A shake that nods "no" is the whole feedback, so it needs no object in the scene. It uses unscaled time, like the transition.
    void OnToggleBlocked(DimensionMode _) => Shake();

    /// <summary>Starts the sideways shake. It does nothing visible when the player turned the shake off in the settings.</summary>
    public void Shake() => shakeStart = Time.unscaledTime;

    /// <summary>The sideways offset of the camera caused by the shake right now. A test hook.</summary>
    public float CurrentShakeOffset => ShakeOffset();

    float ShakeOffset()
    {
        if (!GameSettings.CameraShake) return 0f;
        float elapsed = Time.unscaledTime - shakeStart;
        if (elapsed >= blockedShakeDuration) return 0f;
        float falloff = 1f - elapsed / blockedShakeDuration;
        return blockedShakeAmplitude * falloff * Mathf.Sin(elapsed * blockedShakeFrequency * 2f * Mathf.PI);
    }

    /// <summary>Jumps straight to the target without smoothing.</summary>
    public void Snap()
    {
        if (target != null) focus = TargetPosition;
        focusVelocity = Vector3.zero;
        Apply();
    }

    void LateUpdate()
    {
        if (target != null)
            focus = Vector3.SmoothDamp(focus, TargetPosition, ref focusVelocity, followSmoothTime);
        Apply();
    }

    void OnDisable()
    {
        PlayerRespawn.Respawned -= OnRespawned;
        DimensionManager.ToggleBlocked -= OnToggleBlocked;
        if (cam != null && customProjection)
        {
            cam.ResetProjectionMatrix();
            customProjection = false;
        }
    }

    void Apply()
    {
        float t = Mathf.SmoothStep(0f, 1f, DimensionManager.Blend2D);
        Vector3 offset = Vector3.Lerp(offset3D, offset2D, t);
        // Pitch only: the camera never yaws, so 3D stays a one-point perspective.
        transform.SetPositionAndRotation(focus + offset + Vector3.right * ShakeOffset(), Quaternion.Euler(Mathf.Lerp(pitch3D, 0f, t), 0f, 0f));
        ApplyProjection(t);
    }

    void ApplyProjection(float t)
    {
        if (t <= 0.0001f)
        {
            ClearCustomProjection();
            cam.orthographic = false;
            cam.fieldOfView = fieldOfView;
            return;
        }
        if (t >= 0.9999f)
        {
            ClearCustomProjection();
            cam.orthographic = true;
            cam.orthographicSize = orthographicSize;
            return;
        }

        float aspect = cam.aspect;
        float near = cam.nearClipPlane, far = cam.farClipPlane;
        Matrix4x4 perspective = Matrix4x4.Perspective(fieldOfView, aspect, near, far);
        Matrix4x4 ortho = Matrix4x4.Ortho(-orthographicSize * aspect, orthographicSize * aspect,
                                          -orthographicSize, orthographicSize, near, far);

        // A plain matrix lerp keeps almost full perspective until the very end, because the
        // perspective w term (~distance) dwarfs the ortho one (1). Weighting by the focus distance
        // makes the remaining perspective strength fall off linearly with t.
        float d = Mathf.Max(1f, Vector3.Dot(focus - transform.position, transform.forward));
        float w = d * t / (d * t + (1f - t));

        cam.orthographic = false;
        cam.projectionMatrix = Lerp(perspective, ortho, w);
        customProjection = true;
    }

    void ClearCustomProjection()
    {
        if (!customProjection) return;
        cam.ResetProjectionMatrix();
        customProjection = false;
    }

    static Matrix4x4 Lerp(Matrix4x4 a, Matrix4x4 b, float w)
    {
        var m = new Matrix4x4();
        for (int i = 0; i < 16; i++) m[i] = Mathf.LerpUnclamped(a[i], b[i], w);
        return m;
    }
}
