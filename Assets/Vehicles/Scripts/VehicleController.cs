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
 
    [Header("Input")]
    [Tooltip("If true, player input is ignored and a bot (or other script) drives via SetInput().")]
    [SerializeField] bool externalControl = false;
 
    public float MaxSteerAngle => maxSteerAngle;
    public float MaxSpeed => maxSpeed;
 
    Rigidbody rb;
    InputAction moveAction;
    InputAction brakeAction;
 
    // Values set by bots / AI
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
 
        // Rear-wheel drive, with a speed cap
        float torque = rb.linearVelocity.magnitude < maxSpeed ? throttle * motorTorque : 0f;
        rearLeft.motorTorque = torque;
        rearRight.motorTorque = torque;
 
        // Front-wheel steering
        float angle = steer * maxSteerAngle;
        frontLeft.steerAngle = angle;
        frontRight.steerAngle = angle;
 
        // Brakes
        float brake = braking ? brakeTorque : 0f;
        frontLeft.brakeTorque = brake;
        frontRight.brakeTorque = brake;
        rearLeft.brakeTorque = brake;
        rearRight.brakeTorque = brake;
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