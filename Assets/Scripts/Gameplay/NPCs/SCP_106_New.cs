using FMODUnity;
using UnityEngine;
using UnityEngine.AI;

public class SCP_106_New : MonoBehaviour {
    private enum State : byte {
        Idle,
        Emerging,
        Chasing,
        Attacking,
        CatchingUp,
        Traversing,
        Despawning
    }

    private const float REPATH_DISTANCE_SQR = 0.25f;
    private const float REPATH_RETRY_INTERVAL = 0.5f;
    private const float NAV_SAMPLE_RADIUS = 15;
    private const float LANDING_SAMPLE_RADIUS = 2;
    private const float MIN_WALL_THICKNESS = 0.05f;
    private const float LAUGH_MIN_INTERVAL = 10;
    private const float LAUGH_MAX_INTERVAL = 20;
    private const float EXTEND_CHASE_DIST = 15;

    // Automatic sqr calculation based on the provided EXTEND_CHASE_IN_DIST value
    private const float EXTEND_CHASE_DIST_SQR = EXTEND_CHASE_DIST * EXTEND_CHASE_DIST;

    [Header("Behavior")]
    [SerializeField] private float minChaseDuration;
    [SerializeField] private float chaseExtendTime;
    [SerializeField] private float catchUpDistance;
    [SerializeField] private float catchUpBehindDistance = 2f;
    [SerializeField] private float catchUpRetryDelay = 1f;
    [SerializeField] private float attackRange = 2f;

    [Header("Wall Traverse")]
    [SerializeField] private LayerMask wallLayerMask;
    [SerializeField] private float wallCheckDistance = 5f;
    [SerializeField] private float maxWallThickness = 2.5f;
    [SerializeField] private float wallTraverseCooldown = 5f;
    [SerializeField] private float minDistanceForTraverse = 1f;
    [SerializeField] private float wallRayHeight = 0.5f;
    [SerializeField] private float exitOffset = 0.5f;
    [SerializeField] private float minDetourRatio = 1.5f;

    [Header("Animation Timing")]
    [SerializeField] private float floorEmerge2AnimTime = 2.5f;
    [SerializeField] private float attackAnimTime = 2f;
    [SerializeField] private float despawnAnimTime = 2.6f;
    [SerializeField] private float teslaShockAnimTime = 5f;
    [SerializeField] private float catchUpAnimTime = 1.25f;
    [SerializeField] private float wallTraverseAnimTime = 1f;

    [Header("FMOD Audio")]
    [SerializeField] private EventReference targetHitEvent;
    [SerializeField] private EventReference randomLaughEvent;
    [SerializeField] private EventReference teslaRetreatSound;
    [SerializeField] private EventReference catchUpEvent;
    [SerializeField] private EventReference wallTraverseEvent;
    [SerializeField] private EventReference teleportEvent;

    [Header("References")]
    [SerializeField] private GameObject despawnGoodPrefab;

    // Hash these animator values for mild optimization
    private static readonly int WalkHash = Animator.StringToHash("Walk");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int Despawn1Hash = Animator.StringToHash("Despawn1");
    private static readonly int ShockHash = Animator.StringToHash("Shock");
    private static readonly int CatchUpHash = Animator.StringToHash("CatchUp");
    private static readonly int WallTraverseHash = Animator.StringToHash("WallTraverse");

    private NavMeshAgent agent;
    private Animator animator;
    private Transform activeTarget;

    private State state = State.Idle;
    private bool walkingAllowed = true;
    private bool currentTargetCaptured;
    private bool needsRepath;

    private float stateEndTime;
    private float nextLaughTime;
    private float nextTraverseTime;
    private float nextCatchUpTime;
    private float nextRepathTime;
    private float elapsedChaseTime;

    private float catchUpDistanceSqr;
    private float attackRangeSqr;
    private float sqrDistanceToTarget;

    private Vector3 lastRequestedDestination;
    private Vector3 catchUpSoundPosition;

    #region Unity Lifecycle

    private void Awake() {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        catchUpDistanceSqr = catchUpDistance * catchUpDistance;
        attackRangeSqr = attackRange * attackRange;
    }

    private void Start() {
        // Until additional targets are implemented, 106 chases the player as the sole target immediately
        SetTarget(Player.Instance.transform);
        ChaseTarget();

        // Immediately play the teleport event regardless of target for that THICC sound design
        AudioManager.PlayOneShot(teleportEvent, transform.position);

        // Immediately start playing the chase music event if the target is the player
        // Also in this case resets LoopEndQueued in case it was left true from a previous chase
        if (activeTarget == Player.Instance.transform) {
            MusicManager.Instance.SetTrackParameter("LoopEndQueued", 0);
            MusicManager.Instance.RequestChaseTrack(this, 10, MusicManager.MusicTrack.SCP_106);
        }
    }

    private void Update() {
        elapsedChaseTime += Time.deltaTime;
        float now = Time.time;

        switch (state) {
            case State.Idle:
            case State.Despawning:
                return;
            case State.Emerging:
                // Look at the active target while emerging, and start chasing once done
                transform.LookAt(activeTarget);
                if (now >= stateEndTime) StartChasing(now);
                return;
        }

        // Get the distance between SCP-106 and his current target, using SQR for optimization
        if (activeTarget != null) {
            sqrDistanceToTarget = (activeTarget.position - transform.position).sqrMagnitude;
        }

        // When the chase timer reaches the minimum chase duration (65 seconds)
        // if the target is still within the extend distance (15) subtract the elapsed time by chaseExtendTime
        // This will ensure the chase goes for at least a minute but extends only a little if necessary
        // Otherwise, if the chase time is up then despawn SCP-106
        if (elapsedChaseTime >= minChaseDuration) {
            if (sqrDistanceToTarget <= EXTEND_CHASE_DIST_SQR) elapsedChaseTime -= chaseExtendTime;
            else { Despawn(); return; }
        }

        // If the player is the target and he's already dead at any point in the chase
        // consider him captured and move on with our life (despawn)
        if (activeTarget == Player.Instance.transform && Player.Instance.isDead) {
            currentTargetCaptured = true;
            Despawn();
            return;
        }

        UpdateLaugh(now);

        switch (state) {
            case State.Chasing:
                UpdateChasing(now);
                break;
            case State.Attacking:
                if (now >= stateEndTime) ResumeChasing();
                break;
            case State.CatchingUp:
                if (now >= stateEndTime) {
                    AudioManager.PlayOneShot(catchUpEvent, catchUpSoundPosition);
                    ResumeChasing();
                }
                break;
            case State.Traversing:
                if (now >= stateEndTime) {
                    nextTraverseTime = now + wallTraverseCooldown;
                    ResumeChasing();
                }
                break;
        }
    }

    private void OnDestroy() {
        EntitySystem.Instance.UnregisterEntity(EntitySystem.Instance.cached106Entity, gameObject);
    }

    #endregion

    #region State Logic

    private void StartChasing(float now) {
        nextLaughTime = now;

        EntitySystem.Instance.cached106Entity.chasingPlayer = true;
        RevivalRuntimeEngine.Instance.GiveAchievement("achv_106");

        ResumeChasing();
    }

    private void ResumeChasing() {
        state = State.Chasing;
        agent.isStopped = !walkingAllowed;
        needsRepath = true; // Path was cleared by a warp / agent was halted
        animator.SetTrigger(WalkHash);
    }

    private void UpdateChasing(float now) {
        // Return if there is not active target or walking isn't allowed
        if (activeTarget == null || !walkingAllowed) return;

        // Retrieve the active targets position and the distance to that target
        Vector3 targetPosition = activeTarget.position;
        Vector3 toTarget = targetPosition - transform.position;

        UpdateDestination(now, targetPosition);

        if (TryWallTraverse(now, toTarget, sqrDistanceToTarget)) return;

        if (sqrDistanceToTarget > catchUpDistanceSqr) {
            if (now >= nextCatchUpTime) TryStartCatchUp(now);
            return;
        }

        if (sqrDistanceToTarget <= attackRangeSqr && !currentTargetCaptured) StartAttack(now);
    }

    private void UpdateDestination(float now, Vector3 targetPosition) {
        bool targetMoved = (targetPosition - lastRequestedDestination).sqrMagnitude >= REPATH_DISTANCE_SQR;
        bool pathLost = !agent.hasPath && !agent.pathPending && now >= nextRepathTime;

        if (!needsRepath && !targetMoved && !pathLost) return;

        needsRepath = false;
        lastRequestedDestination = targetPosition;
        nextRepathTime = now + REPATH_RETRY_INTERVAL;
        agent.SetDestination(targetPosition);
    }

    private void UpdateLaugh(float now) {
        if (currentTargetCaptured || now < nextLaughTime) return;

        AudioManager.PlayOneShot(randomLaughEvent);
        nextLaughTime = now + Random.Range(LAUGH_MIN_INTERVAL, LAUGH_MAX_INTERVAL);
    }

    private void StartAttack(float now) {
        state = State.Attacking;
        stateEndTime = now + attackAnimTime;
        HaltAgent();
        animator.SetTrigger(AttackHash);
    }

    private void TryStartCatchUp(float now) {
        Vector3 targetPosition = activeTarget.position;
        Vector3 desiredPositionBehind = targetPosition - activeTarget.forward * catchUpBehindDistance;
        Vector3 desiredPositionForward = targetPosition + activeTarget.forward * 5;
        Vector3 finalDesiredPos;

        // 50/50 chance SCP-106 will teleport catchUpBehindDistance behind the player or 5 in front
        if (Random.Range(0, 2) == 0) finalDesiredPos = desiredPositionBehind;
        else finalDesiredPos = desiredPositionForward;

        catchUpSoundPosition = finalDesiredPos;
        state = State.CatchingUp;
        stateEndTime = now + catchUpAnimTime;
        animator.SetTrigger(CatchUpHash);

        if (!TryFindNavMeshPosition(finalDesiredPos, targetPosition, out Vector3 validPosition) ||
            !CanTeleportAgent(validPosition, targetPosition - validPosition)) {
            nextCatchUpTime = now + catchUpRetryDelay;
            return;
        }

        // Place a decal on the spot SCP-106 teleported to for some environmental coolness
        Instantiate(despawnGoodPrefab, transform.position, Quaternion.Euler(90f, 0f, 0f));

        // Play both the gerduh-uh-uh-uh goop sounds and the new teleport one once teleported
        AudioManager.PlayOneShot(teleportEvent, transform.position);
        AudioManager.PlayOneShot(catchUpEvent, transform.position);
    }

    private void BeginDespawn(int animHash, float duration, bool tesla) {
        if (state == State.Despawning) return;
        state = State.Despawning;

        if (tesla) AudioManager.PlayOneShot(teslaRetreatSound, transform.position);
        MusicManager.Instance.SetTrackParameter("LoopEndQueued", 1);
        MusicManager.Instance.ReleaseChaseTrack(this);

        activeTarget = null;

        Instantiate(despawnGoodPrefab, transform.position, Quaternion.Euler(90f, 0f, 0f));
        HaltAgent();
        animator.SetTrigger(animHash);

        Destroy(gameObject, duration);
    }

    #endregion

    #region Wall Traverse

    private bool TryWallTraverse(float now, Vector3 toTarget, float sqrDistance) {
        if (now < nextTraverseTime) return false;
        if (sqrDistance < minDistanceForTraverse * minDistanceForTraverse) return false;
        if (minDetourRatio > 0f && !IsPathObstructed(Mathf.Sqrt(sqrDistance))) return false;

        // Horizontal only, so a target on a different height doesn't tilt the ray into floors/ceilings
        toTarget.y = 0f;
        float flatDistance = toTarget.magnitude;
        if (flatDistance < 0.01f) return false;

        Vector3 direction = toTarget / flatDistance;
        Vector3 origin = transform.position;
        origin.y += wallRayHeight;

        if (!Physics.Raycast(origin, direction, out RaycastHit entry, Mathf.Min(flatDistance, wallCheckDistance),
                wallLayerMask, QueryTriggerInteraction.Ignore)) return false;

        // If the wall is thicker than maxWallThickness the back ray starts inside it and finds nothing
        float backStart = entry.distance + maxWallThickness;
        if (!Physics.Raycast(origin + direction * backStart, -direction, out RaycastHit exit, maxWallThickness,
                wallLayerMask, QueryTriggerInteraction.Ignore)) return false;

        float exitDistance = backStart - exit.distance;
        if (exitDistance - entry.distance < MIN_WALL_THICKNESS) return false;

        Vector3 landing = origin + direction * (exitDistance + exitOffset);
        if (!NavMesh.SamplePosition(landing, out NavMeshHit navHit, LANDING_SAMPLE_RADIUS, NavMesh.AllAreas)) return false;

        // Reject samples that snapped back to the near side of the wall
        if (Vector3.Dot(navHit.position - origin, direction) < exitDistance) return false;

        return StartTraverse(now, navHit.position, direction);
    }

    private bool StartTraverse(float now, Vector3 exitPosition, Vector3 forward) {
        if (!CanTeleportAgent(exitPosition, forward)) return false;

        state = State.Traversing;
        stateEndTime = now + wallTraverseAnimTime;

        AudioManager.PlayOneShot(wallTraverseEvent, transform.position);
        animator.SetTrigger(WallTraverseHash);
        return true;
    }

    // True when the agent has no route, or the route is a big detour compared to the straight line
    private bool IsPathObstructed(float straightDistance) {
        if (agent.pathPending) return false;
        if (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete) return true;
        return agent.remainingDistance > straightDistance * minDetourRatio;
    }

    #endregion

    #region Private Utilities

    private bool CanTeleportAgent(Vector3 position, Vector3 forward) {
        agent.ResetPath();
        agent.velocity = Vector3.zero;

        if (!agent.Warp(position)) return false;

        forward.y = 0f; // Keep the model upright
        if (forward.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(forward);

        agent.isStopped = true;
        return true;
    }

    private void HaltAgent() {
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
    }

    private static bool TryFindNavMeshPosition(Vector3 desired, Vector3 fallback, out Vector3 validPosition) {
        if (NavMesh.SamplePosition(desired, out NavMeshHit hit, NAV_SAMPLE_RADIUS, NavMesh.AllAreas) ||
            NavMesh.SamplePosition(fallback, out hit, NAV_SAMPLE_RADIUS, NavMesh.AllAreas)) {
            validPosition = hit.position;
            return true;
        }

        validPosition = Vector3.zero;
        return false;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Sets the active target for SCP-106, taking in a transform.
    /// </summary>
    /// <param name="target">Transform of the new intended target.</param>
    public void SetTarget(Transform target) { activeTarget = target; }

    /// <summary> 
    /// Tells SCP-106 to being emerging and set's the global state end time 
    /// to the current time + the emerging animation time
    /// </summary>
    public void ChaseTarget() {
        // Return if there is no target or the state isn't IDLE
        if (activeTarget == null || state != State.Idle) return;

        // Set the state to EMERGING and set the global state end time to
        // the current time + the emerging animation time
        state = State.Emerging;
        stateEndTime = Time.time + floorEmerge2AnimTime;
    }

    /// <summary>
    /// Allows or Disallows SCP-106 from walking.
    /// </summary>
    /// <param name="allowWalking">Should SCP-106 be able to walk?</param>
    public void AllowWalking(bool allowWalking) {
        walkingAllowed = allowWalking;
        if (state == State.Chasing) agent.isStopped = !allowWalking;
    }

    /// <summary>
    /// Triggered via animation event on the SCP-106 model. Checks if he can kill the target.
    /// </summary>
    public void AttackTargetCheck() {
        if (activeTarget == null || state != State.Attacking) return;
        if (sqrDistanceToTarget > attackRangeSqr) return;

        // Looks like SCP-106 is the one to kill the player,
        // so trigger the capture sound and call KillPlayer();
        AudioManager.PlayOneShot(targetHitEvent, transform.position);
        Player.Instance.KillPlayer(3, 0.2f, 0, "Subject D-9341. Body partially decomposed by what is assumed to be SCP-106's \"corrosion\" effect. Body disposed of via incineration.");

        // Active target is now "captured," we can despawn now
        currentTargetCaptured = true;
        Despawn();
    }

    // Public despawning methods, one for regular and one for the tesla
    public void Despawn() { BeginDespawn(Despawn1Hash, despawnAnimTime, false); }
    public void DespawnTesla() { BeginDespawn(ShockHash, teslaShockAnimTime, true); }

    #endregion
}