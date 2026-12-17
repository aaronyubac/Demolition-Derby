using UnityEngine;
using UnityEngine.InputSystem;
 
[RequireComponent(typeof(Rigidbody))]
public class VehicleController : MonoBehaviour
{
    [Header("Wheel Colliders")]
    [SerializeField] WheelCollider frontLeft;
    [SerializeField] WheelCollider frontRight;
    [SerializeField] WheelCollider rearLeft;
    [SerializeField] WheelCollider rearRight;
 
    [Header("Wheel Meshes")]
    [SerializeField] Transform frontLeftMesh;
    [SerializeField] Transform frontRightMesh;
    [SerializeField] Transform rearLeftMesh;
    [SerializeField] Transform rearRightMesh;
 
    [Header("Tuning")]
    [SerializeField] float motorTorque = 1800f;
    [SerializeField] float brakeTorque = 4000f;
    [SerializeField] float maxSteerAngle = 30f;
    [SerializeField] float maxSpeed = 25f; // m/s
    [SerializeField] Vector3 centerOfMassOffset = new Vector3(0f, -0.6f, 0f);
 
    [Header("Cartoon Handling")]
    [Tooltip("Extra push forward or backward, in m/s per second. Higher = snappier take-off.")]
    [SerializeField] float driveAcceleration = 16f;
    [Tooltip("How hard the car swaps direction when you press the opposite key (forward <-> reverse), in m/s per second. Higher = less delay.")]
    [SerializeField] float turnAroundAcceleration = 70f;
    [Tooltip("How quickly the car slows down when you let go of the throttle, in m/s per second.")]
    [SerializeField] float coastDeceleration = 6f;
    [Tooltip("Top reverse speed as a fraction of top speed.")]
    [SerializeField, Range(0.2f, 1f)] float reverseSpeedFraction = 0.75f;
    [Tooltip("How fast the car spins when steering, in degrees per second, at low speed and at top speed.")]
    [SerializeField] float turnRateLow = 140f;
    [SerializeField] float turnRateHigh = 85f;
    [Tooltip("How quickly the car reaches that spin. Higher = twitchier.")]
    [SerializeField] float turnResponse = 700f;
    [Tooltip("How quickly sideways sliding is killed, per second. Higher = more grip, lower = more drifty.")]
    [SerializeField] float sidewaysGrip = 2.5f;
    [Tooltip("How quickly the steering wheels reach full lock, per second.")]
    [SerializeField] float steerResponse = 12f;
    [Tooltip("Extra push toward the ground while driving, so the car feels heavy and planted.")]
    [SerializeField] float extraDownforce = 6f;

    [Header("Input")]
    [Tooltip("If true, player input is ignored and a bot (or other script) drives via SetInput().")]
    [SerializeField] bool externalControl = false;
 
    public float MaxSteerAngle => maxSteerAngle;
    public float MaxSpeed => maxSpeed;
 
    Rigidbody rb;
    InputAction moveAction;
    InputAction brakeAction;
 
    // Values set by bots / AI
    float smoothedSteer;
    float extThrottle;
    float extSteer;
    bool extBrake;
 
    /// <summary>Drive the car from code. throttle/steer in [-1, 1].</summary>
    public void SetInput(float throttle, float steer, bool brake)
    {
        extThrottle = Mathf.Clamp(throttle, -1f, 1f);
        extSteer = Mathf.Clamp(steer, -1f, 1f);
        extBrake = brake;
    }

        // --- Garage upgrades ---
    bool baseStatsCaptured;
    float baseMotorTorque, baseMaxSpeed, baseMaxSteerAngle;
    float[] baseSidewaysStiffness;

    public void ApplyStats(float speedMultiplier, float handlingMultiplier)
    {
        var allWheels = new[] { frontLeft, frontRight, rearLeft, rearRight };

        if (!baseStatsCaptured)
        {
            baseStatsCaptured = true;
            baseMotorTorque = motorTorque;
            baseMaxSpeed = maxSpeed;
            baseMaxSteerAngle = maxSteerAngle;
            baseSidewaysStiffness = new float[allWheels.Length];
            for (int i = 0; i < allWheels.Length; i++)
                if (allWheels[i] != null) baseSidewaysStiffness[i] = allWheels[i].sidewaysFriction.stiffness;
        }

        motorTorque = baseMotorTorque * speedMultiplier;
        maxSpeed = baseMaxSpeed * speedMultiplier;
        maxSteerAngle = baseMaxSteerAngle * (1f + (handlingMultiplier - 1f) * 0.5f);

        for (int i = 0; i < allWheels.Length; i++)
        {
            if (allWheels[i] == null) continue;
            var friction = allWheels[i].sidewaysFriction;
            friction.stiffness = baseSidewaysStiffness[i] * handlingMultiplier;
            allWheels[i].sidewaysFriction = friction;
        }
    }
 
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass += centerOfMassOffset; // low center of mass = fewer rollovers
 
        if (externalControl) return; // bots don't need input actions
 
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddBinding("<Gamepad>/leftStick");
 
        brakeAction = new InputAction("Brake", InputActionType.Button, "<Keyboard>/space");
        brakeAction.AddBinding("<Gamepad>/buttonSouth");
    }
 
    void OnEnable()
    {
        moveAction?.Enable();
        brakeAction?.Enable();
    }
 
    void OnDisable()
    {
        moveAction?.Disable();
        brakeAction?.Disable();
    }
 
    void FixedUpdate()
    {
        float throttle, steer;
        bool braking;
 
        if (externalControl)
        {
            throttle = extThrottle;
            steer = extSteer;
            braking = extBrake;
        }
        else
        {
            Vector2 move = moveAction.ReadValue<Vector2>();
            throttle = move.y;
            steer = move.x;
            braking = brakeAction.IsPressed();
        }
 
        float dt = Time.fixedDeltaTime;
        bool grounded = IsGrounded();

        Vector3 forward = transform.forward;
        float forwardSpeed = Vector3.Dot(rb.linearVelocity, forward);   // + forward, - reverse
        float forwardCap = maxSpeed;
        float reverseCap = maxSpeed * reverseSpeedFraction;

        bool hasThrottle = Mathf.Abs(throttle) > 0.1f;
        bool opposing = hasThrottle && Mathf.Abs(forwardSpeed) > 0.3f && Mathf.Sign(throttle) != Mathf.Sign(forwardSpeed);

        // Wheels still spin and push, with a speed cap for each direction
        bool underCap = throttle >= 0f ? forwardSpeed < forwardCap : -forwardSpeed < reverseCap;
        float torque = underCap ? throttle * motorTorque : 0f;
        rearLeft.motorTorque = torque;
        rearRight.motorTorque = torque;

        // Front-wheel steering, reaching full lock quickly
        smoothedSteer = Mathf.MoveTowards(smoothedSteer, steer, steerResponse * dt);
        float angle = smoothedSteer * maxSteerAngle;
        frontLeft.steerAngle = angle;
        frontRight.steerAngle = angle;

        // Brakes. Pressing the opposite direction does not use them, so reversing is not held back.
        float brake = braking ? brakeTorque : 0f;
        frontLeft.brakeTorque = brake;
        frontRight.brakeTorque = brake;
        rearLeft.brakeTorque = brake;
        rearRight.brakeTorque = brake;

        if (!grounded) return;

        // Garage upgrades also make the car quicker off the line
        float power = baseStatsCaptured && baseMotorTorque > 0f ? motorTorque / baseMotorTorque : 1f;

        if (opposing)
        {
            // Swap direction almost instantly: push hard toward the new direction until the car is moving that way
            rb.AddForce(forward * Mathf.Sign(throttle) * turnAroundAcceleration * dt, ForceMode.VelocityChange);
        }
        else if (hasThrottle)
        {
            if (underCap)
                rb.AddForce(forward * throttle * driveAcceleration * power * dt, ForceMode.VelocityChange);
        }
        else if (!braking)
        {
            // No throttle: roll to a stop quickly instead of coasting forever
            float slow = Mathf.Min(coastDeceleration * dt, Mathf.Abs(forwardSpeed));
            rb.AddForce(-forward * Mathf.Sign(forwardSpeed) * slow, ForceMode.VelocityChange);
        }

        // Cartoon turning: the car spins quickly and snaps to the steering, even at low speed
        float speedFraction = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / Mathf.Max(1f, maxSpeed));
        float turnRate = Mathf.Lerp(turnRateLow, turnRateHigh, speedFraction) * Mathf.Deg2Rad;
        float lowSpeedFade = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 3f);          // no spinning on the spot
        float targetYaw = smoothedSteer * turnRate * lowSpeedFade * (forwardSpeed >= 0f ? 1f : -1f);
        float yaw = Vector3.Dot(rb.angularVelocity, transform.up);
        float newYaw = Mathf.MoveTowards(yaw, targetYaw, turnResponse * Mathf.Deg2Rad * dt);
        rb.AddTorque(transform.up * (newYaw - yaw), ForceMode.VelocityChange);

        // Grip: slide sideways a little, then straighten out
        Vector3 sideways = Vector3.Project(rb.linearVelocity, transform.right);
        rb.AddForce(-sideways * Mathf.Min(1f, sidewaysGrip * dt), ForceMode.VelocityChange);

        // Heavy, planted feel
        rb.AddForce(Vector3.down * extraDownforce, ForceMode.Acceleration);
    }

    bool IsGrounded()
    {
        return frontLeft.isGrounded || frontRight.isGrounded || rearLeft.isGrounded || rearRight.isGrounded;
    }

    void Update()
    {
        SyncWheel(frontLeft, frontLeftMesh);
        SyncWheel(frontRight, frontRightMesh);
        SyncWheel(rearLeft, rearLeftMesh);
        SyncWheel(rearRight, rearRightMesh);
    }
 
    static void SyncWheel(WheelCollider col, Transform mesh)
    {
        if (mesh == null) return;
        col.GetWorldPose(out Vector3 pos, out Quaternion rot);
        mesh.SetPositionAndRotation(pos, rot);
    }
}