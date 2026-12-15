using UnityEngine;
 
/// <summary>
/// Basic demolition-derby bot. Picks the nearest living car, steers at it,
/// and rams it. Backs off after a hit to build a run-up, and reverses out
/// when stuck. Requires VehicleController.externalControl = true.
/// </summary>
[RequireComponent(typeof(VehicleController))]
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(Rigidbody))]
public class BotController : MonoBehaviour
{
    enum State { Chase, Reverse }
 
    [Header("Targeting")]
    [SerializeField] float retargetInterval = 0.5f;
    [Tooltip("How many seconds ahead to predict the target's position.")]
    [SerializeField] float leadTime = 0.4f;
 
    [Header("Steering")]
    [Tooltip("Angle (deg) at which the bot applies full steering lock.")]
    [SerializeField] float fullSteerAngle = 35f;
    [Tooltip("Above this angle the bot slows down to turn instead of drifting wide.")]
    [SerializeField] float sharpTurnAngle = 70f;
    [SerializeField] float sharpTurnThrottle = 0.4f;
 
    [Header("Ramming")]
    [SerializeField] float backOffTime = 0.9f;       // reverse time after hitting a car
    [SerializeField] float minRunUpDistance = 10f;   // keep backing off until at least this far
 
    [Header("Stuck Recovery")]
    [SerializeField] float stuckSpeed = 1.5f;
    [SerializeField] float stuckTime = 1.5f;
    [SerializeField] float unstuckReverseTime = 1.2f;
 
    [Header("Debug")]
    [SerializeField] bool drawGizmos = true;
 
    VehicleController vehicle;
    Health health;
    Rigidbody rb;
 
    Rigidbody targetRb;
    Health targetHealth;
    float nextRetargetTime;
 
    State state = State.Chase;
    float stateEndTime;
    float stuckTimer;
 
    void Awake()
    {
        vehicle = GetComponent<VehicleController>();
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody>();
    }
 
    void FixedUpdate()
    {
        if (health.IsDead)
        {
            vehicle.SetInput(0f, 0f, true);
            return;
        }
 
        if (Time.time >= nextRetargetTime || TargetInvalid())
        {
            PickTarget();
            nextRetargetTime = Time.time + retargetInterval;
        }
 
        if (targetRb == null)
        {
            vehicle.SetInput(0f, 0f, true); // nobody left to hit
            return;
        }
 
        UpdateStuckDetection();
 
        switch (state)
        {
            case State.Chase: DoChase(); break;
            case State.Reverse: DoReverse(); break;
        }
    }
 
    bool TargetInvalid() => targetRb == null || targetHealth == null || targetHealth.IsDead;
 
    void PickTarget()
    {
        targetRb = null;
        targetHealth = null;
        float best = float.MaxValue;
 
        var vehicles = FindObjectsByType<VehicleController>(FindObjectsSortMode.None);
        foreach (var v in vehicles)
        {
            if (v.gameObject == gameObject) continue;
            if (!v.TryGetComponent(out Health h) || h.IsDead) continue;
            if (!v.TryGetComponent(out Rigidbody otherRb)) continue;
 
            float d = (v.transform.position - transform.position).sqrMagnitude;
            if (d < best)
            {
                best = d;
                targetRb = otherRb;
                targetHealth = h;
            }
        }
    }
 
    // Where we want to aim, flattened onto the ground plane
    Vector3 FlatToTarget()
    {
        Vector3 aimPoint = targetRb.position + targetRb.linearVelocity * leadTime;
        Vector3 to = aimPoint - transform.position;
        to.y = 0f;
        return to;
    }
 
    float AngleToTarget(Vector3 flatTo)
    {
        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        return Vector3.SignedAngle(fwd, flatTo, Vector3.up); // + = target is to the right
    }
 
    void DoChase()
    {
        Vector3 to = FlatToTarget();
        float angle = AngleToTarget(to);
 
        float steer = Mathf.Clamp(angle / fullSteerAngle, -1f, 1f);
        float throttle = Mathf.Abs(angle) > sharpTurnAngle ? sharpTurnThrottle : 1f;
 
        vehicle.SetInput(throttle, steer, false);
    }
 
    void DoReverse()
    {
        Vector3 to = FlatToTarget();
        float angle = AngleToTarget(to);
 
        // Reversing flips steering: wheels turned right swing the nose left.
        // So steer opposite to the target's side to rotate the nose toward it.
        float steer = -Mathf.Clamp(angle / fullSteerAngle, -1f, 1f);
        vehicle.SetInput(-1f, steer, false);
 
        bool timeUp = Time.time >= stateEndTime;
        bool farEnough = to.magnitude >= minRunUpDistance;
        if (timeUp && (farEnough || to.magnitude < 0.1f))
            EnterState(State.Chase, 0f);
        else if (Time.time >= stateEndTime + 2f) // don't back up forever
            EnterState(State.Chase, 0f);
    }
 
    void UpdateStuckDetection()
    {
        if (state != State.Chase) { stuckTimer = 0f; return; }
 
        if (rb.linearVelocity.magnitude < stuckSpeed) stuckTimer += Time.fixedDeltaTime;
        else stuckTimer = 0f;
 
        if (stuckTimer >= stuckTime)
        {
            stuckTimer = 0f;
            EnterState(State.Reverse, unstuckReverseTime);
        }
    }
 
    void EnterState(State s, float duration)
    {
        state = s;
        stateEndTime = Time.time + duration;
    }
 
    void OnCollisionEnter(Collision collision)
    {
        // After smacking another car, back off and line up another run
        if (state == State.Chase && collision.gameObject.GetComponentInParent<VehicleController>() != null)
            EnterState(State.Reverse, backOffTime);
    }
 
    void OnDrawGizmosSelected()
    {
        if (!drawGizmos || !Application.isPlaying || targetRb == null) return;
        Gizmos.color = state == State.Chase ? Color.red : Color.yellow;
        Gizmos.DrawLine(transform.position + Vector3.up, targetRb.position + Vector3.up);
    }
}
 