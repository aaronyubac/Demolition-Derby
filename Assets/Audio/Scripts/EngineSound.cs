using UnityEngine;

/// <summary>
/// Driving sounds for a car: the engine (pitch and volume follow speed) and the tire skid
/// (plays when the car is moving forward and turning).
/// Goes on the Car prefab. By default only the player's car makes these sounds.
/// Both stay silent in the garage (there is no race there), while paused, and once the car is wrecked.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class EngineSound : MonoBehaviour
{
    [Tooltip("Also give the bots engine and skid sounds. They are heard from a distance.")]
    [SerializeField] bool playOnBots = false;

    [Tooltip("Bot sounds are this much quieter than the player's.")]
    [SerializeField, Range(0f, 1f)] float botVolumeScale = 0.6f;

    Rigidbody body;
    VehicleController vehicle;
    AudioSource engineSource;
    AudioSource skidSource;
    AudioLibrary library;
    bool isBot;
    bool skidding;
    float smoothedSpeed;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        vehicle = GetComponent<VehicleController>();
        isBot = GetComponent<BotController>() != null;
    }

    void Start()
    {
        library = AudioManager.Library;
        if (library == null || (isBot && !playOnBots))
        {
            enabled = false;
            return;
        }

        if (library.engineLoop != null)
        {
            engineSource = CreateSource(library.engineLoop, true);
            engineSource.volume = 0f;
            engineSource.Play();
        }

        if (library.driftClip != null)
            skidSource = CreateSource(library.driftClip, false);
    }

    AudioSource CreateSource(AudioClip clip, bool loop)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = loop;
        source.playOnAwake = false;
        source.spatialBlend = isBot ? 1f : 0f;   // the player hears their own car flat
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 6f;
        source.maxDistance = 60f;
        return source;
    }

    void Update()
    {
        bool carRunning = vehicle == null || vehicle.enabled;       // wrecking switches this off
        bool raceActive = GameManager.Instance != null;               // no sounds in the garage
        bool paused = Time.timeScale == 0f;
        bool audible = carRunning && raceActive && !paused;
        float botScale = isBot ? botVolumeScale : 1f;

        Vector3 velocity = body.linearVelocity;   // Unity 6 name; use body.velocity on older versions

        // ---------------------------------------------------------------- engine
        if (engineSource != null)
        {
            float target01 = Mathf.Clamp01(velocity.magnitude / Mathf.Max(0.1f, library.engineMaxSpeed));

            // Smoothed in real time so the engine "revs" up and down instead of jumping
            smoothedSpeed = Mathf.MoveTowards(smoothedSpeed, target01, Time.unscaledDeltaTime * 2.5f);
            engineSource.pitch = Mathf.Lerp(library.engineMinPitch, library.engineMaxPitch, smoothedSpeed);

            float volume = audible
                ? Mathf.Lerp(library.engineIdleVolume, library.engineVolume, smoothedSpeed) * botScale
                : 0f;
            engineSource.volume = Mathf.MoveTowards(engineSource.volume, volume, Time.unscaledDeltaTime * 2f);
        }

        // ---------------------------------------------------------------- skid
        if (skidSource != null)
        {
            float forwardSpeed = Vector3.Dot(velocity, transform.forward);
            float turnRate = Mathf.Abs(body.angularVelocity.y);

            // Starting needs a clear turn; it only ends once the turn has clearly eased (no flicker)
            bool wantsSkid = skidding
                ? forwardSpeed > library.driftMinSpeed * 0.6f && turnRate > library.driftMinTurnRate * 0.5f
                : forwardSpeed > library.driftMinSpeed && turnRate > library.driftMinTurnRate;
            skidding = wantsSkid && audible;

            if (skidding)
            {
                // Louder for a faster, sharper turn
                float strength = Mathf.Clamp01(Mathf.InverseLerp(library.driftMinTurnRate * 0.5f,
                                                                 library.driftMinTurnRate * 2.5f, turnRate));
                float volume = library.driftVolume * Mathf.Lerp(0.5f, 1f, strength) * botScale;

                if (!skidSource.isPlaying)
                {
                    skidSource.volume = volume;
                    skidSource.Play();
                }
                else
                {
                    skidSource.volume = Mathf.MoveTowards(skidSource.volume, volume, Time.unscaledDeltaTime * 3f);
                }
            }
            else if (skidSource.isPlaying)
            {
                // The turn ended: fade the skid out instead of cutting it off
                skidSource.volume = Mathf.MoveTowards(skidSource.volume, 0f, Time.unscaledDeltaTime * 4f);
                if (skidSource.volume <= 0.01f) skidSource.Stop();
            }
        }
    }
}
