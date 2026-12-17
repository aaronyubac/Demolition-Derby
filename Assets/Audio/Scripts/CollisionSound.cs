using UnityEngine;

/// <summary>
/// Plays a crash sound when this car hits another car.
/// The sound depends on this car's body: crate = light, can = medium, fridge = heavy.
/// Each car plays its own sound, so a crate hitting a fridge is heard as both.
/// Louder for harder hits. Hits on walls and the ground make no sound.
/// Goes on the Car prefab.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CollisionSound : MonoBehaviour
{
    Rigidbody body;
    VehicleCustomizer customizer;
    float nextAllowedTime;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        customizer = GetComponent<VehicleCustomizer>();
    }

    void OnCollisionEnter(Collision collision)
    {
        var library = AudioManager.Library;
        if (library == null || AudioManager.Instance == null) return;
        if (Time.time < nextAllowedTime) return;

        // Only car against car
        var otherCar = collision.gameObject.GetComponentInParent<VehicleDeath>();
        if (otherCar == null || otherCar.gameObject == gameObject) return;

        // Same measure the damage script uses: how much the car's speed changed
        float impact = collision.impulse.magnitude / body.mass;
        if (impact < library.minImpactSpeed) return;

        int bodyLevel = customizer != null ? customizer.BodyLevel : 1;
        var clip = library.CrashClipForBody(bodyLevel);
        if (clip == null) return;

        nextAllowedTime = Time.time + 0.2f;

        float loudness = Mathf.InverseLerp(library.minImpactSpeed, library.hardImpactSpeed, impact);
        float volume = library.crashVolume * Mathf.Lerp(0.35f, 1f, loudness);
        float pitch = Random.Range(0.94f, 1.06f);

        AudioManager.Instance.PlayAt(clip, collision.GetContact(0).point, volume, pitch);
    }
}
