using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Demolition-derby bot. It ROAMS the whole map between random waypoints, then picks a car to
/// hunt (spread out so bots don't all chase the same car), rams it a couple of times, and goes
/// back to roaming. It will also snap at a car that drives right past it.
/// Uses the NavMesh to route around walls and arena edges, and short-range probes to steer
/// around objects the NavMesh doesn't know about. Backs off after a hit to build a run-up,
/// and escapes when wedged.
/// Requires VehicleController.externalControl = true.
/// </summary>
[RequireComponent(typeof(VehicleController))]
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(Rigidbody))]
public class BotController : MonoBehaviour
{
    enum State { Chase, Reverse }
    enum Mode { Roam, Attack }

    [Header("Roaming (moves around the map)")]
    [Tooltip("How long (seconds) the bot cruises around the map between attacks: a random time in this range.")]
    [SerializeField] float roamTimeMin = 6f;
    [SerializeField] float roamTimeMax = 12f;
    [Tooltip("How long (seconds) it hunts one car before going back to roaming.")]
    [SerializeField] float attackTimeMin = 7f;
    [SerializeField] float attackTimeMax = 12f;
    [Tooltip("After this many hits on cars it breaks off the attack and goes roaming again (hit and run).")]
    [SerializeField] int hitsPerAttack = 2;
    [Tooltip("After an attack, ignore passing cars for this long so bots don't clump up.")]
    [SerializeField] float postAttackCalm = 5f;
    [Tooltip("While roaming, a car closer than this (metres) is attacked on the spot. 0 = never.")]
    [SerializeField] float aggroRange = 8f;
    [Tooltip("Roam waypoints are at least this far (metres) from the bot, so it crosses the map.")]
    [SerializeField] float roamMinDistance = 25f;
    [SerializeField] float roamArriveDistance = 6f;
    [Tooltip("Pick a new waypoint if this one hasn't been reached after this many seconds.")]
    [SerializeField] float roamPointTimeout = 18f;
    [Tooltip("Top speed (m/s) while roaming. Attacking is full speed.")]
    [SerializeField] float roamSpeed = 14f;
    [Tooltip("Only used when the scene has no NavMesh: roam within this radius of the spawn point.")]
    [SerializeField] float fallbackRoamRadius = 30f;

    [Header("Target Choice (variety)")]
    [Tooltip("Score added for each other bot already hunting that car. Higher = bots pick different victims.")]
    [SerializeField] float spreadPenalty = 14f;
    [Tooltip("Score added for the car this bot attacked last time, so it moves on to someone else.")]
    [SerializeField] float repeatTargetPenalty = 25f;
    [Tooltip("Below 1 makes the player a slightly more likely victim.")]
    [SerializeField] float playerFavor = 0.85f;

    [Header("Targeting")]
    [Tooltip("How often (seconds) a roaming bot checks for a car close enough to attack.")]
    [SerializeField] float retargetInterval = 0.5f;
    [Tooltip("How many seconds ahead to predict the target's position.")]
    [SerializeField] float leadTime = 0.4f;

    [Header("Pathfinding (NavMesh)")]
    [Tooltip("Route around obstacles using the baked NavMesh. Falls back to driving straight at the target if no NavMesh exists.")]
    [SerializeField] bool usePathfinding = true;
    [SerializeField] float repathInterval = 0.25f;
    [Tooltip("A path corner counts as reached within this distance. Cars turn wide, so keep this large.")]
    [SerializeField] float cornerReachDistance = 4f;
    [Tooltip("How far from the car/target to look for the nearest NavMesh point.")]
    [SerializeField] float navSampleDistance = 3f;

    [Header("Obstacle Avoidance (probes)")]
    [Tooltip("Steer around anything the NavMesh missed: props, crates, pillars.")]
    [SerializeField] bool useAvoidance = true;
    [Tooltip("Which layers count as obstacles. Other cars are always ignored so bots can still ram.")]
    [SerializeField] LayerMask obstacleMask = ~0;
    [SerializeField] float probeRadius = 0.6f;
    [Tooltip("Height above the car's pivot the probes start from.")]
    [SerializeField] float probeHeight = 0.8f;
    [SerializeField] float probeLength = 5f;
    [Tooltip("Extra probe length per m/s of speed, so fast bots look further ahead.")]
    [SerializeField] float probeLengthPerSpeed = 0.4f;
    [SerializeField] float whiskerAngle = 35f;
    [SerializeField] float avoidStrength = 1.5f;
    [Tooltip("Throttle multiplier when an obstacle is right ahead.")]
    [SerializeField] float avoidSlowdown = 0.5f;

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
    [Tooltip("Counts as stuck if the bot hasn't moved this far (metres) within Stuck Time. Distance-based, so jitter against a wall can't hide it.")]
    [SerializeField] float progressDistance = 1.5f;
    [SerializeField] float stuckTime = 1.5f;
    [SerializeField] float unstuckReverseTime = 1.2f;
    [Tooltip("After backing out, drive forward turning toward open space for this long.")]
    [SerializeField] float escapeTime = 0.9f;
    [Tooltip("With no NavMesh route and no clear line to the target, the bot slides around the obstacle on one committed side until the line is clear.")]
    [SerializeField] float circumventLateral = 15f;
    [Tooltip("If still blocked after this long, switch to the other side (the first choice was a dead end).")]
    [SerializeField] float circumventTimeout = 10f;

    [Header("Debug")]
    [SerializeField] bool drawGizmos = true;

    // Live readout: select the bot in play mode and read these in the Inspector.
#pragma warning disable 0414
    [Header("Debug Readout (read-only)")]
    [SerializeField] string dbgState;
    [SerializeField] float dbgSpeed;
    [SerializeField] float dbgStuckTimer;
    [SerializeField] bool dbgPathValid;
    [SerializeField] bool dbgDirectClear;
    [SerializeField] bool dbgLineOfSight;
    [SerializeField] float dbgCircumventSide;
    [SerializeField] float dbgProbeLeft, dbgProbeCenter, dbgProbeRight;
#pragma warning restore 0414

    const int MaxCorners = 32;

    VehicleController vehicle;
    Health health;
    Rigidbody rb;

    static readonly List<BotController> AllBots = new List<BotController>();

    Rigidbody targetRb;
    Health targetHealth;
    Rigidbody lastTargetRb;

    // Roam / attack cycle
    Mode mode = Mode.Roam;
    float modeEndTime;
    float aggroAllowedFrom;
    float nextAggroCheck;
    int hitsThisAttack;
    Vector3 roamPoint;
    bool hasRoamPoint;
    float roamPointTime;
    Vector3 homePosition;
    NavMeshPath roamCheckPath;
    bool navBoundsChecked, navBoundsValid;
    Bounds navBounds;

    // Pathfinding state
    NavMeshPath navPath;
    readonly Vector3[] corners = new Vector3[MaxCorners];
    int cornerCount;
    int cornerIndex;
    bool pathValid;
    bool directClear = true; // true = nothing blocks a straight line to the target
    float nextRepathTime;

    // Avoidance state
    readonly RaycastHit[] hitBuffer = new RaycastHit[8];
    float lastLeft, lastCenter, lastRight, lastProbeLength;

    // State machine
    State state = State.Chase;
    float stateEndTime;
    float stuckTimer;

    // Recovery state
    bool reverseIsUnstuck;
    float reverseStartTime;
    float reverseBlockedTimer;
    float unstuckSide = 1f;      // +1 = open space is to the right
    int stuckAttempts;
    float lastStuckTime = -999f;
    float escapeUntil;
    float escapeSteer;
    float circumventSide;           // 0 = not going around anything, +1 = around the right, -1 = around the left
    float circumventStart;
    float losClearSince = -1f;
    bool hasLineOfSight = true;     // nothing solid (except cars) between us and the target
    float nextLosCheck;
    Vector3 progressAnchor;
    Vector3 reverseAnchor;

    void Awake()
    {
        vehicle = GetComponent<VehicleController>();
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody>();
        navPath = new NavMeshPath();
        roamCheckPath = new NavMeshPath();
    }

    void OnEnable() { AllBots.Add(this); }
    void OnDisable() { AllBots.Remove(this); }

    void Start()
    {
        homePosition = transform.position;
        StartRoam(true);   // spread out over the map first, then start hunting
    }

    // The car this bot is currently hunting (null while roaming). Other bots read this to pick different victims.
    Rigidbody CurrentVictim => mode == Mode.Attack ? targetRb : null;

    // Where the bot is heading right now: its victim, or its roam waypoint.
    Vector3 GoalPosition => (mode == Mode.Attack && targetRb != null) ? targetRb.position : roamPoint;
    Vector3 GoalVelocity => (mode == Mode.Attack && targetRb != null) ? targetRb.linearVelocity : Vector3.zero;
    bool HasGoal => mode == Mode.Roam ? hasRoamPoint : targetRb != null;

    void FixedUpdate()
    {
        if (health.IsDead)
        {
            vehicle.SetInput(0f, 0f, true);
            return;
        }

        UpdateMode();

        if (!HasGoal)
        {
            vehicle.SetInput(0f, 0f, true);
            return;
        }

        if (Time.time >= nextRepathTime)
            UpdatePath();

        UpdateLineOfSight();

        UpdateStuckDetection();

        switch (state)
        {
            case State.Chase: DoChase(); break;
            case State.Reverse: DoReverse(); break;
        }
    }

    // ---------- Roam / attack cycle ----------

    void UpdateMode()
    {
        if (mode == Mode.Attack)
        {
            // Hit and run: stop after a few hits, when time is up, or when the victim is gone
            if (TargetInvalid() || Time.time >= modeEndTime || hitsThisAttack >= hitsPerAttack)
                StartRoam(false);
            return;
        }

        // Roaming: head for the waypoint, then pick another one
        if (!hasRoamPoint ||
            FlatDistance(transform.position, roamPoint) < roamArriveDistance ||
            Time.time - roamPointTime > roamPointTimeout)
            PickRoamPoint();

        if (Time.time < nextAggroCheck) return;
        nextAggroCheck = Time.time + retargetInterval;

        if (Time.time >= modeEndTime)
        {
            StartAttack(PickAttackTarget());
        }
        else if (aggroRange > 0f && Time.time >= aggroAllowedFrom)
        {
            var close = NearestEnemyWithin(aggroRange);
            if (close != null) StartAttack(close);
        }
    }

    void StartRoam(bool atSpawn)
    {
        if (mode == Mode.Attack && targetRb != null) lastTargetRb = targetRb;

        mode = Mode.Roam;
        targetRb = null;
        targetHealth = null;
        modeEndTime = Time.time + (atSpawn
            ? Random.Range(roamTimeMin * 0.4f, roamTimeMax * 0.7f)
            : Random.Range(roamTimeMin, roamTimeMax));
        aggroAllowedFrom = Time.time + postAttackCalm;
        PickRoamPoint();
        OnGoalChanged();
    }

    void StartAttack(VehicleController victim)
    {
        if (victim == null || !victim.TryGetComponent(out Health h) || !victim.TryGetComponent(out Rigidbody victimRb))
        {
            // Nobody to hit right now: keep roaming a while longer
            modeEndTime = Time.time + Random.Range(roamTimeMin, roamTimeMax);
            return;
        }

        mode = Mode.Attack;
        targetRb = victimRb;
        targetHealth = h;
        hitsThisAttack = 0;
        modeEndTime = Time.time + Random.Range(attackTimeMin, attackTimeMax);
        OnGoalChanged();
    }

    void OnGoalChanged()
    {
        nextRepathTime = 0f;   // new goal, route to it right away
        circumventSide = 0f;
    }

    bool TargetInvalid() => targetRb == null || targetHealth == null || targetHealth.IsDead;

    // Chooses a victim with some variety: near cars score better, but a car that other bots
    // are already hunting, or that this bot hit last time, scores worse. A little randomness on top.
    VehicleController PickAttackTarget()
    {
        VehicleController best = null;
        float bestScore = float.MaxValue;

        foreach (var v in FindObjectsByType<VehicleController>())
        {
            if (v.gameObject == gameObject) continue;
            if (!v.TryGetComponent(out Health h) || h.IsDead) continue;
            if (!v.TryGetComponent(out Rigidbody otherRb)) continue;

            float score = FlatDistance(v.transform.position, transform.position);

            int hunters = 0;
            foreach (var bot in AllBots)
                if (bot != this && bot.CurrentVictim == otherRb) hunters++;
            score += hunters * spreadPenalty;

            if (otherRb == lastTargetRb) score += repeatTargetPenalty;
            if (!v.TryGetComponent<BotController>(out _)) score *= playerFavor;

            score *= Random.Range(0.75f, 1.3f);

            if (score < bestScore)
            {
                bestScore = score;
                best = v;
            }
        }

        return best;
    }

    VehicleController NearestEnemyWithin(float range)
    {
        VehicleController nearest = null;
        float best = range * range;

        foreach (var v in FindObjectsByType<VehicleController>())
        {
            if (v.gameObject == gameObject) continue;
            if (!v.TryGetComponent(out Health h) || h.IsDead) continue;

            float d = Flat(v.transform.position - transform.position).sqrMagnitude;
            if (d < best)
            {
                best = d;
                nearest = v;
            }
        }

        return nearest;
    }

    // ---------- Roam waypoints ----------

    void PickRoamPoint()
    {
        roamPointTime = Time.time;
        hasRoamPoint = true;

        Vector3 farthest = transform.position;
        float farthestDistance = -1f;

        for (int i = 0; i < 16; i++)
        {
            if (!RandomArenaPoint(out Vector3 candidate)) continue;
            if (!IsReachable(candidate)) continue;

            float d = FlatDistance(candidate, transform.position);
            if (d >= roamMinDistance)
            {
                roamPoint = candidate;
                OnGoalChanged();
                return;
            }

            if (d > farthestDistance)
            {
                farthestDistance = d;
                farthest = candidate;
            }
        }

        if (farthestDistance >= 0f)
        {
            roamPoint = farthest;
        }
        else
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            roamPoint = transform.position + new Vector3(dir.x, 0f, dir.y) * roamMinDistance;
        }
        OnGoalChanged();
    }

    bool RandomArenaPoint(out Vector3 point)
    {
        point = Vector3.zero;

        if (usePathfinding && GetNavBounds(out Bounds b))
        {
            const float edge = 3f;
            float x = Random.Range(b.min.x + edge, Mathf.Max(b.min.x + edge, b.max.x - edge));
            float z = Random.Range(b.min.z + edge, Mathf.Max(b.min.z + edge, b.max.z - edge));
            if (!NavMesh.SamplePosition(new Vector3(x, b.center.y, z), out NavMeshHit hit, navSampleDistance * 4f, NavMesh.AllAreas))
                return false;
            point = hit.position;
            return true;
        }

        Vector2 c = Random.insideUnitCircle * fallbackRoamRadius;
        point = homePosition + new Vector3(c.x, 0f, c.y);
        return true;
    }

    // With a NavMesh, only use waypoints the bot can actually drive to (not walled-off areas)
    bool IsReachable(Vector3 point)
    {
        if (!usePathfinding || !GetNavBounds(out _)) return true;
        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit start, navSampleDistance, NavMesh.AllAreas)) return true;
        return NavMesh.CalculatePath(start.position, point, NavMesh.AllAreas, roamCheckPath) &&
               roamCheckPath.status == NavMeshPathStatus.PathComplete;
    }

    bool GetNavBounds(out Bounds bounds)
    {
        if (!navBoundsChecked)
        {
            navBoundsChecked = true;
            var triangulation = NavMesh.CalculateTriangulation();
            if (triangulation.vertices != null && triangulation.vertices.Length > 0)
            {
                navBounds = new Bounds(triangulation.vertices[0], Vector3.zero);
                foreach (var vertex in triangulation.vertices) navBounds.Encapsulate(vertex);
                navBoundsValid = true;
            }
        }

        bounds = navBounds;
        return navBoundsValid;
    }

    // ---------- Pathfinding ----------

    void UpdatePath()
    {
        nextRepathTime = Time.time + repathInterval;
        pathValid = false;
        directClear = true;
        cornerCount = 0;

        if (!usePathfinding) return;

        // Snap both ends onto the NavMesh. If either is off it, fall back to a straight chase.
        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit startHit, navSampleDistance, NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(GoalPosition, out NavMeshHit endHit, navSampleDistance, NavMesh.AllAreas))
            return;

        // Raycast returns true when something (a wall or the edge of the mesh) blocks the line.
        directClear = !NavMesh.Raycast(startHit.position, endHit.position, out _, NavMesh.AllAreas);
        if (directClear) return;

        if (NavMesh.CalculatePath(startHit.position, endHit.position, NavMesh.AllAreas, navPath) &&
            navPath.status != NavMeshPathStatus.PathInvalid)
        {
            cornerCount = navPath.GetCornersNonAlloc(corners);
            if (cornerCount > 1)
            {
                pathValid = true;
                cornerIndex = 1; // corner 0 is where we are now
            }
        }
    }

    // The point the bot steers toward: the next path corner if the way is blocked,
    // otherwise the target's predicted position.
    Vector3 GetAimPoint()
    {
        // No route and no clear line: slide around the obstacle on a committed side
        // (it never flips mid-way, so the bot can't oscillate along the wall).
        if (!pathValid && !hasLineOfSight && circumventSide != 0f)
        {
            Vector3 toTarget = Flat(GoalPosition - transform.position).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, toTarget);
            return transform.position + (right * circumventSide + toTarget * 0.25f) * circumventLateral;
        }

        Vector3 lead = GoalPosition + GoalVelocity * leadTime;
        if (!pathValid) return lead;

        Vector3 pos = transform.position;
        while (cornerIndex < cornerCount - 1 && FlatDistance(pos, corners[cornerIndex]) < cornerReachDistance)
            cornerIndex++;

        return corners[cornerIndex];
    }

    // ---------- Obstacle avoidance ----------

    // Distance to the nearest obstacle along dir, or 'length' if the way is clear.
    // Ignores the ground, ramps, our own colliders and other cars (those are targets).
    float Probe(Vector3 dir, float length)
    {
        Vector3 origin = transform.position + Vector3.up * probeHeight;
        int n = Physics.SphereCastNonAlloc(origin, probeRadius, dir, hitBuffer, length,
                                           obstacleMask, QueryTriggerInteraction.Ignore);
        float nearest = length;
        for (int i = 0; i < n; i++)
        {
            RaycastHit h = hitBuffer[i];
            if (h.distance <= 0f) continue;                       // already overlapping at the start
            if (h.normal.y > 0.7f) continue;                      // floor or gentle ramp
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.GetComponentInParent<VehicleController>() != null) continue;
            if (h.distance < nearest) nearest = h.distance;
        }
        return nearest;
    }

    void ApplyAvoidance(ref float steer, ref float throttle, float aimAngle)
    {
        lastLeft = lastCenter = lastRight = 0f;
        if (!useAvoidance) return;

        float length = probeLength + rb.linearVelocity.magnitude * probeLengthPerSpeed;
        lastProbeLength = length;

        Vector3 fwd = Flat(transform.forward).normalized;
        float centerDist = Probe(fwd, length);
        float leftDist = Probe(Quaternion.AngleAxis(-whiskerAngle, Vector3.up) * fwd, length);
        float rightDist = Probe(Quaternion.AngleAxis(whiskerAngle, Vector3.up) * fwd, length);

        // If the target is in front of that obstacle (e.g. a car next to a wall), don't flinch from it.
        bool targetAhead = Mathf.Abs(aimAngle) < 25f &&
                           FlatDistance(GoalPosition, transform.position) < centerDist;

        lastCenter = targetAhead ? 0f : 1f - centerDist / length;
        lastLeft = 1f - leftDist / length;
        lastRight = 1f - rightDist / length;

        float avoid = lastLeft - lastRight; // + = more blocked on the left, so steer right
        if (lastCenter > 0.2f && Mathf.Abs(avoid) < 0.15f)
            avoid = (aimAngle >= 0f ? 1f : -1f) * lastCenter; // dead ahead: turn toward the target's side

        steer = Mathf.Clamp(steer + avoid * avoidStrength, -1f, 1f);
        throttle = Mathf.Min(throttle, Mathf.Lerp(1f, avoidSlowdown, lastCenter));
    }

    void UpdateLineOfSight()
    {
        if (Time.time < nextLosCheck) return;
        nextLosCheck = Time.time + 0.1f;

        Vector3 to = Flat(GoalPosition - transform.position);
        float dist = to.magnitude;
        // Clear if nothing solid sits between us and the target (cars are ignored by Probe).
        hasLineOfSight = dist < 0.01f || Probe(to / dist, dist) >= dist - 0.75f;

        if (hasLineOfSight)
        {
            if (losClearSince < 0f) losClearSince = Time.time;
            if (Time.time - losClearSince > 0.4f) circumventSide = 0f; // clear for a moment: resume the direct chase
        }
        else
        {
            losClearSince = -1f;
            if (circumventSide == 0f)
            {
                circumventSide = OpenSide();
                circumventStart = Time.time;
            }
            else if (Time.time - circumventStart > circumventTimeout)
            {
                circumventSide = -circumventSide; // first side was a dead end, try the other
                circumventStart = Time.time;
            }
        }
    }

    // +1 if there's more open space to the right of the car, -1 if to the left.
    float OpenSide()
    {
        Vector3 fwd = Flat(transform.forward).normalized;
        float left = Probe(Quaternion.AngleAxis(-70f, Vector3.up) * fwd, 6f);
        float right = Probe(Quaternion.AngleAxis(70f, Vector3.up) * fwd, 6f);
        if (Mathf.Approximately(left, right)) return Random.value < 0.5f ? 1f : -1f;
        return right > left ? 1f : -1f;
    }

    // ---------- Steering ----------

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    static float FlatDistance(Vector3 a, Vector3 b) => Flat(a - b).magnitude;

    float AngleToTarget(Vector3 flatTo)
    {
        return Vector3.SignedAngle(Flat(transform.forward), flatTo, Vector3.up); // + = aim point is to the right
    }

    void DoChase()
    {
        // Just backed out of a jam: drive forward, turning toward open space.
        if (Time.time < escapeUntil)
        {
            vehicle.SetInput(0.8f, escapeSteer, false);
            return;
        }

        Vector3 to = Flat(GetAimPoint() - transform.position);
        float angle = AngleToTarget(to);

        float steer = Mathf.Clamp(angle / fullSteerAngle, -1f, 1f);
        float throttle = Mathf.Abs(angle) > sharpTurnAngle ? sharpTurnThrottle : 1f;

        ApplyAvoidance(ref steer, ref throttle, angle);

        // Roaming is a relaxed cruise; attacking is flat out
        if (mode == Mode.Roam && rb.linearVelocity.magnitude > roamSpeed) throttle = 0f;

        vehicle.SetInput(throttle, steer, false);
    }

    void DoReverse()
    {
        if (reverseIsUnstuck)
        {
            // Back out swinging the nose toward open space (reversing flips steering).
            vehicle.SetInput(-1f, -unstuckSide * 0.8f, false);
        }
        else
        {
            Vector3 to = Flat(GetAimPoint() - transform.position);
            float angle = AngleToTarget(to);
            // Steer opposite to the aim point's side to rotate the nose toward it.
            float steer = -Mathf.Clamp(angle / fullSteerAngle, -1f, 1f);
            vehicle.SetInput(-1f, steer, false);
        }

        // Something behind us? Distance-based, like the stuck check. Give up reversing and drive out instead.
        if (Time.time - reverseStartTime > 0.4f)
        {
            if (FlatDistance(transform.position, reverseAnchor) >= 0.5f)
            {
                reverseAnchor = transform.position;
                reverseBlockedTimer = 0f;
            }
            else
            {
                reverseBlockedTimer += Time.fixedDeltaTime;
            }
        }
        else
        {
            reverseAnchor = transform.position; // grace period while the car gets moving
        }

        if (reverseBlockedTimer > 0.5f)
        {
            StartEscape();
            return;
        }

        bool timeUp = Time.time >= stateEndTime;

        if (reverseIsUnstuck)
        {
            if (timeUp) StartEscape();
            return;
        }

        float targetDistance = FlatDistance(GoalPosition, transform.position);
        // A run-up only makes sense with a clear line to the target; if a wall is in the way, just resume.
        bool farEnough = targetDistance >= minRunUpDistance || !directClear;

        if (timeUp && farEnough)
            EnterState(State.Chase, 0f);
        else if (Time.time >= stateEndTime + 2f) // don't back up forever
            EnterState(State.Chase, 0f);
    }

    void StartEscape()
    {
        if (!reverseIsUnstuck) unstuckSide = OpenSide();
        escapeSteer = unstuckSide;
        escapeUntil = Time.time + escapeTime;
        if (!hasLineOfSight)
        {
            circumventSide = unstuckSide; // keep going the way that was open
            circumventStart = Time.time;
        }
        EnterState(State.Chase, 0f);
    }

    void UpdateStuckDetection()
    {
        if (state != State.Chase || Time.time < escapeUntil) { ResetProgress(); return; }

        if (FlatDistance(transform.position, progressAnchor) >= progressDistance)
        {
            ResetProgress(); // we're getting somewhere
            return;
        }

        stuckTimer += Time.fixedDeltaTime;

        if (stuckTimer >= stuckTime)
        {
            stuckTimer = 0f;

            // Stuck again soon after the last time? Escalate: back out longer and try the other side.
            stuckAttempts = (Time.time - lastStuckTime < 6f) ? stuckAttempts + 1 : 1;
            lastStuckTime = Time.time;

            unstuckSide = OpenSide();
            if (stuckAttempts % 2 == 0) unstuckSide = -unstuckSide;

            // Stuck on the way to a roam waypoint twice: that waypoint is bad, choose another
            if (mode == Mode.Roam && stuckAttempts >= 2) PickRoamPoint();

            float duration = unstuckReverseTime * Mathf.Min(1f + 0.5f * (stuckAttempts - 1), 3f);
            EnterState(State.Reverse, duration, true);
        }
    }

    void ResetProgress()
    {
        progressAnchor = transform.position;
        stuckTimer = 0f;
    }

    void LateUpdate()
    {
        dbgState = health.IsDead ? "Dead"
                 : !HasGoal ? "No goal"
                 : state == State.Reverse ? (reverseIsUnstuck ? "Reverse (unstuck)" : "Reverse (back off)")
                 : Time.time < escapeUntil ? "Escape"
                 : (!pathValid && !hasLineOfSight && circumventSide != 0f) ? "Chase (going around)"
                 : mode == Mode.Roam ? "Roam"
                 : "Attack";
        dbgSpeed = rb.linearVelocity.magnitude;
        dbgStuckTimer = stuckTimer;
        dbgPathValid = pathValid;
        dbgDirectClear = directClear;
        dbgLineOfSight = hasLineOfSight;
        dbgCircumventSide = circumventSide;
        dbgProbeLeft = lastLeft;
        dbgProbeCenter = lastCenter;
        dbgProbeRight = lastRight;
    }

    void EnterState(State s, float duration, bool unstuck = false)
    {
        state = s;
        stateEndTime = Time.time + duration;
        reverseIsUnstuck = unstuck;
        reverseStartTime = Time.time;
        reverseBlockedTimer = 0f;
        reverseAnchor = transform.position;
        ResetProgress();
        if (s == State.Chase) nextRepathTime = 0f; // we may have moved a lot, so re-route
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.GetComponentInParent<VehicleController>() == null) return;

        // Roaming bots just carry on. Attacking bots count the hit, then back off and line up another run.
        if (mode != Mode.Attack) return;

        hitsThisAttack++;
        if (state == State.Chase && Time.time >= escapeUntil)
            EnterState(State.Reverse, backOffTime);
    }

    void OnDrawGizmosSelected()
    {
        if (!drawGizmos || !Application.isPlaying || !HasGoal) return;

        Gizmos.color = mode == Mode.Roam ? new Color(0.3f, 0.6f, 1f) : (state == State.Chase ? Color.red : Color.yellow);
        Gizmos.DrawLine(transform.position + Vector3.up, GoalPosition + Vector3.up);
        if (mode == Mode.Roam) Gizmos.DrawWireSphere(roamPoint + Vector3.up, 1f);

        // Cyan = the NavMesh route the bot is following around an obstacle
        if (pathValid)
        {
            Gizmos.color = Color.cyan;
            Vector3 prev = transform.position + Vector3.up;
            for (int i = cornerIndex; i < cornerCount; i++)
            {
                Vector3 p = corners[i] + Vector3.up;
                Gizmos.DrawLine(prev, p);
                Gizmos.DrawWireSphere(p, 0.5f);
                prev = p;
            }
        }

        // Probes: green = clear, red = blocked
        if (useAvoidance && lastProbeLength > 0f)
        {
            Vector3 origin = transform.position + Vector3.up * probeHeight;
            Vector3 fwd = Flat(transform.forward).normalized;
            DrawProbe(origin, fwd, lastCenter);
            DrawProbe(origin, Quaternion.AngleAxis(-whiskerAngle, Vector3.up) * fwd, lastLeft);
            DrawProbe(origin, Quaternion.AngleAxis(whiskerAngle, Vector3.up) * fwd, lastRight);
        }
    }

    void DrawProbe(Vector3 origin, Vector3 dir, float blocked)
    {
        Gizmos.color = Color.Lerp(Color.green, Color.red, blocked);
        Gizmos.DrawLine(origin, origin + dir * lastProbeLength);
    }
}