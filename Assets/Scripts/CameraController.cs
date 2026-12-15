using UnityEngine;

/// <summary>
/// Smooth third-person chase camera for Skylanes.
/// Features dynamic speed FOV zoom, camera shake, and cinematic victory tracking.
/// </summary>
public class CameraController : MonoBehaviour
{
    public static CameraController Instance { get; private set; }

    [Header("Target & Offsets")]
    public Transform target;
    public Vector3 offset = new Vector3(0f, 2.2f, -5.2f);
    public float lookAheadDistance = 6.0f;
    public float lookUpOffset = 0.8f;

    [Header("Smoothing")]
    public float followSpeedX = 14f;
    public float followSpeedY = 10f;
    public float followSpeedZ = 25f;

    [Header("Dynamic FOV")]
    public float minFOV = 58f;
    public float maxFOV = 74f;
    public float fovLerpSpeed = 5f;

    private Camera cam;
    private float shakeTimer = 0f;
    private float shakeIntensity = 0f;
    private Vector3 currentPos;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
    }

    private void Start()
    {
        if (target == null && ShipController.Instance != null)
        {
            target = ShipController.Instance.transform;
        }

        if (target != null)
        {
            currentPos = target.position + offset;
            transform.position = currentPos;
        }
    }

    public void Shake(float duration, float intensity)
    {
        shakeTimer = duration;
        shakeIntensity = intensity;
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            if (ShipController.Instance != null) target = ShipController.Instance.transform;
            if (target == null) return;
        }

        Vector3 targetPos = target.position + offset;

        // Smooth position follow with per-axis damping
        currentPos.x = Mathf.Lerp(currentPos.x, targetPos.x, followSpeedX * Time.deltaTime);
        currentPos.y = Mathf.Lerp(currentPos.y, targetPos.y, followSpeedY * Time.deltaTime);
        currentPos.z = Mathf.Lerp(currentPos.z, targetPos.z, followSpeedZ * Time.deltaTime);

        // Screen shake
        Vector3 shakeOffset = Vector3.zero;
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            shakeOffset = Random.insideUnitSphere * shakeIntensity;
        }

        transform.position = currentPos + shakeOffset;

        // Dynamic FOV based on ship speed
        if (cam != null && ShipController.Instance != null)
        {
            float speedRatio = Mathf.InverseLerp(ShipController.Instance.minSpeed, 50f, ShipController.Instance.CurrentSpeed);
            float targetFOV = Mathf.Lerp(minFOV, maxFOV, speedRatio);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFOV, fovLerpSpeed * Time.deltaTime);
        }

        // Look slightly forward and down the track
        Vector3 lookTarget = target.position + (Vector3.forward * lookAheadDistance) + (Vector3.up * lookUpOffset);
        transform.rotation = Quaternion.LookRotation(lookTarget - transform.position);
    }
}
