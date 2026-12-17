using UnityEngine;

/// <summary>
/// Gives the player's first-person camera some life:
///  - The view widens as the car speeds up (a sense of speed).
///  - The camera leans a little into turns.
///  - The camera shakes when the car crashes into something. Harder hits shake more.
/// Goes on the Car prefab root. Bots ignore it. Assumes nothing else moves the camera.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CameraEffects : MonoBehaviour
{
    [Tooltip("Leave empty to use the camera inside this car.")]
    [SerializeField] Camera cameraToMove;

    [Header("Speed")]
    [Tooltip("Extra field of view at top speed, in degrees.")]
    [SerializeField] float speedFovBoost = 14f;
    [Tooltip("Speed in metres per second that gives the full boost.")]
    [SerializeField] float speedForFullBoost = 25f;
    [SerializeField] float fovSmoothing = 4f;

    [Header("Leaning into turns")]
    [Tooltip("Most the camera tilts sideways, in degrees.")]
    [SerializeField] float maxLean = 3.5f;
    [SerializeField] float leanPerTurnRate = 2.5f;
    [SerializeField] float leanSmoothing = 5f;

    [Header("Crash shake")]
    [Tooltip("Hits softer than this (speed change in m/s) don't shake the camera.")]
    [SerializeField] float minImpact = 3f;
    [Tooltip("Hits at or above this give the strongest shake.")]
    [SerializeField] float hardImpact = 15f;
    [SerializeField] float maxShakeOffset = 0.12f;   // metres
    [SerializeField] float maxShakeRoll = 5f;        // degrees
    [SerializeField] float shakeSpeed = 28f;
    [Tooltip("How quickly the shake dies away, per second.")]
    [SerializeField] float shakeDecay = 1.8f;

    Rigidbody body;
    Transform cam;
    Vector3 basePosition;
    Quaternion baseRotation;
    float baseFov;
    float lean;
    float trauma;   // 0 = still, 1 = full shake

    void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    void Start()
    {
        // Bots don't have a view of their own
        if (GetComponent<BotController>() != null)
        {
            enabled = false;
            return;
        }

        if (cameraToMove == null) cameraToMove = GetComponentInChildren<Camera>(true);
        if (cameraToMove == null)
        {
            enabled = false;
            return;
        }

        cam = cameraToMove.transform;
        basePosition = cam.localPosition;
        baseRotation = cam.localRotation;
        baseFov = cameraToMove.fieldOfView;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!enabled) return;

        // Same measure the damage script uses: how much the car's speed changed
        float impact = collision.impulse.magnitude / body.mass;
        if (impact < minImpact) return;

        float strength = Mathf.InverseLerp(minImpact, hardImpact, impact);
        trauma = Mathf.Clamp01(Mathf.Max(trauma, Mathf.Lerp(0.3f, 1f, strength)));
    }

    void LateUpdate()
    {
        if (cam == null) return;

        Vector3 velocity = body.linearVelocity;   // Unity 6 name; use body.velocity on older versions
        float speed01 = Mathf.Clamp01(velocity.magnitude / Mathf.Max(0.1f, speedForFullBoost));

        // ---------------------------------------------------------------- wider view at speed
        float targetFov = baseFov + speedFovBoost * speed01;
        cameraToMove.fieldOfView = Mathf.Lerp(cameraToMove.fieldOfView, targetFov, 1f - Mathf.Exp(-fovSmoothing * Time.deltaTime));

        // ---------------------------------------------------------------- lean into turns
        // Turning right (positive spin about Y) leans the camera right, which is a negative roll.
        float targetLean = Mathf.Clamp(-body.angularVelocity.y * leanPerTurnRate, -maxLean, maxLean) * speed01;
        lean = Mathf.Lerp(lean, targetLean, 1f - Mathf.Exp(-leanSmoothing * Time.deltaTime));

        // ---------------------------------------------------------------- crash shake
        Vector3 shakeOffset = Vector3.zero;
        float shakeRoll = 0f;

        if (trauma > 0f)
        {
            // Squaring makes small shakes subtle and big ones violent
            float amount = trauma * trauma;
            float t = Time.time * shakeSpeed;
            shakeOffset = new Vector3(Noise(t, 0f), Noise(t, 10f), Noise(t, 20f)) * (maxShakeOffset * amount);
            shakeRoll = Noise(t, 30f) * maxShakeRoll * amount;
            trauma = Mathf.Max(0f, trauma - shakeDecay * Time.deltaTime);
        }

        cam.localPosition = basePosition + shakeOffset;
        cam.localRotation = baseRotation * Quaternion.Euler(0f, 0f, lean + shakeRoll);
    }

    // Smooth random value between -1 and 1
    static float Noise(float time, float seed)
    {
        return Mathf.PerlinNoise(time, seed) * 2f - 1f;
    }
}
