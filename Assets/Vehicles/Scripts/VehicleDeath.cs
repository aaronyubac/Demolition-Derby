using System;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class VehicleDeath : MonoBehaviour
{
    [Header("Wreck Behavior")]
    [SerializeField] float wreckBrakeTorque = 1500f; // lets the car coast to a stop
    [SerializeField] bool darkenOnDeath = true;
    [SerializeField] Color wreckColor = new Color(0.12f, 0.12f, 0.12f);
    [SerializeField] ParticleSystem smokeEffect;     // optional, plays on death
    [SerializeField] AudioSource wreckSound;         // optional, plays on death

    /// <summary>Raised once when any car is wrecked. Game rules (last car standing) can listen to this.</summary>
    public static event Action<VehicleDeath> Wrecked;

    public bool IsWrecked { get; private set; }

    Health health;

    void Awake()
    {
        health = GetComponent<Health>();
    }

    void OnEnable()
    {
        health.onDeath.AddListener(OnDeath);
    }

    void OnDisable()
    {
        health.onDeath.RemoveListener(OnDeath);
    }

    void OnDeath()
    {
        if (IsWrecked) return;
        IsWrecked = true;

        // Stop driving. Disabling the scripts alone would leave the last motor
        // torque applied, so zero the wheels as well.
        foreach (var wheel in GetComponentsInChildren<WheelCollider>())
        {
            wheel.motorTorque = 0f;
            wheel.steerAngle = 0f;
            wheel.brakeTorque = wreckBrakeTorque;
        }

        if (TryGetComponent(out VehicleController controller)) controller.enabled = false;
        if (TryGetComponent(out BotController bot)) bot.enabled = false;

        if (darkenOnDeath)
        {
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
                r.material.color = wreckColor;
        }

        if (smokeEffect != null) smokeEffect.Play();
        if (wreckSound != null) wreckSound.Play();

        Wrecked?.Invoke(this);
    }
}