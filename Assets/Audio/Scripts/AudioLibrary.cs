using UnityEngine;

/// <summary>
/// Every sound in the game, in one place. AudioManager reads this at startup.
/// Replace any clip here with your own and nothing else needs to change.
/// The asset lives at Assets/Audio/Resources/AudioLibrary.asset
/// (create it with Tools > Demolition Derby > Audio > Create Audio Library).
/// </summary>
[CreateAssetMenu(menuName = "Demolition Derby/Audio Library", fileName = "AudioLibrary")]
public class AudioLibrary : ScriptableObject
{
    [Header("Background music (loops, can be turned off)")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 0.35f;

    [Header("Driving sound (the player's car)")]
    [Tooltip("A looping engine sound. Its pitch rises with speed.")]
    public AudioClip engineLoop;
    [Range(0f, 1f)] public float engineIdleVolume = 0.15f;
    [Range(0f, 1f)] public float engineVolume = 0.4f;
    public float engineMinPitch = 0.7f;
    public float engineMaxPitch = 1.8f;
    [Tooltip("Speed in metres per second at which the engine reaches its highest pitch. 25 is about 90 km/h.")]
    public float engineMaxSpeed = 25f;

    [Header("Tire skid (plays when the car is moving forward and turning)")]
    [Tooltip("A one-shot skid sound. It plays when a turn starts and fades out when the turn ends.")]
    public AudioClip driftClip;
    [Range(0f, 1f)] public float driftVolume = 0.6f;
    [Tooltip("The car must be moving forward faster than this (m/s) for the skid to play.")]
    public float driftMinSpeed = 5f;
    [Tooltip("How fast the car must be turning (radians per second) for the skid to start. Lower = skids more easily.")]
    public float driftMinTurnRate = 0.8f;

    [Header("Car crashes (car hits car). The sound depends on the body of the car that is hit.")]
    [Tooltip("Body 1, the wooden crate")]
    public AudioClip crashBody1Clip;
    [Tooltip("Body 2, the metal can")]
    public AudioClip crashBody2Clip;
    [Tooltip("Body 3, the fridge")]
    public AudioClip crashBody3Clip;
    [Range(0f, 1f)] public float crashVolume = 0.8f;
    [Tooltip("Hits softer than this (speed change in m/s) make no sound.")]
    public float minImpactSpeed = 2f;
    [Tooltip("Hits at or above this speed change play at full volume.")]
    public float hardImpactSpeed = 12f;

    /// <summary>The crash sound for a body level (1 = crate, 2 = can, 3 = fridge).</summary>
    public AudioClip CrashClipForBody(int bodyLevel)
    {
        switch (bodyLevel)
        {
            case 3: return crashBody3Clip;
            case 2: return crashBody2Clip;
            default: return crashBody1Clip;
        }
    }

    [Header("Car eliminated")]
    public AudioClip eliminatedClip;
    [Range(0f, 1f)] public float eliminatedVolume = 1f;

    [Header("Race result (plays when the race ends)")]
    public AudioClip firstPlaceClip;
    public AudioClip secondPlaceClip;
    public AudioClip thirdPlaceClip;
    [Tooltip("Played when the player finishes 4th or lower.")]
    public AudioClip didNotPlaceClip;
    [Range(0f, 1f)] public float resultVolume = 1f;
    [Tooltip("Seconds to wait after the final elimination, so the two sounds don't overlap.")]
    public float resultDelay = 1.0f;

    public static AudioLibrary Load()
    {
        return Resources.Load<AudioLibrary>("AudioLibrary");
    }
}
