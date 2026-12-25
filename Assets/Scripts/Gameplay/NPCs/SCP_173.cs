using FMODUnity;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// A rather poorly written script to handle SCP-173 logic but it took forever to get here
/// and it otherwise works fine so I'm afraid to touch it beyond adding on to it.
/// TODO: Refactor this one day.
/// </summary>
public class SCP_173 : MonoBehaviour {
    // Values pertaining to the max amount of failed door open attempts per difficulty
    // before a door is allowed to be downed on the next failure
    private const int SAFE_DOOR_BASH_AMOUNT = 20;
    private const int EUCLID_DOOR_BASH_AMOUNT = 10;
    private const int KETER_DOOR_BASH_AMOUNT = 5;

    private const float ROAM_SPEED = 10f;
    private const float ROAM_INTERVAL = 5f;
    private const float ROAM_RADIUS = 10f;
    private const float DOOR_CHECK_RADIUS = 2f;
    private const float CHASE_SPEED = 200f;
    private const float HORROR_SOUND_DISTANCE_THRESHOLD = 5f;
    private const float REPATH_DISTANCE_SQR = 0.25f;
    private const int MAX_DOOR_COLLIDERS = 32;
    private const float MIN_CREAK_TIME = 5;
    private const float MAX_CREAK_TIME = 15;
    private const int VIS_ROWS = 5;
    private const int VIS_COLUMS = 5;
    private const int VIS_DEPTH = 3;

    [Header("Appearance")]
    [SerializeField] private int chosenModel;

    [Header("Status")]
    public bool isVisibleByPlayer;
    public bool disableKilling;

    [SerializeField] private bool isVisibleByAnyNPC;
    [SerializeField] private bool alreadySeenByPlayer;
    [SerializeField] private bool hasTarget;

    [Header("Behavior")]
    [SerializeField, Range(0f, 1f)] float doorOpenChance = 0.3f;
    [SerializeField, Range(1f, 10f)] float doorCheckInterval = 10;
    [SerializeField] private float maxTargetDistance;

    [Header("Posing")]
    [SerializeField] private string[] poseAnimations;

    [Header("Detection")]
    [SerializeField] private float maxVisibilityRange = 20f;
    [SerializeField] private LayerMask obstructionMask;
    [SerializeField] private float visibilityCheckInterval = 0.1f;
    [SerializeField] private float scaryVisPadding;

    [Header("Audio")]
    [SerializeField] private GameObject movementSource;
    [SerializeField] private StudioEventEmitter tensionEmitter;
    [SerializeField] private EventReference neckBreakSound;
    [SerializeField] private EventReference idleCreakSound;
    [SerializeField] private float horrorSoundResetDelay = 1f;

    private readonly Plane[] frustumPlanes = new Plane[6];
    private readonly Collider[] doorColliders = new Collider[MAX_DOOR_COLLIDERS];
    private int[] poseAnimationHashes;
    private Vector3 lastRequestedDestination;

    private BoxCollider m_visBox;

    private Camera playerCamera;
    private NavMeshAgent navMeshAgent;
    private Transform playerTransform;
    private Animator animator;

    private Vector3 roamDestination;
    private Transform target;
    private float roamTimer;
    private float visibilityTimer;
    private float notVisibleTimer;
    private bool horrorSoundReady = true;
    private bool hasPlayedDistanceHorrorSound = false;
    private int currentDoorBang;

    private float m_idleCreakTimer;
    private float m_idleCraekWaitTime;

    #region Unity Lifecycle

    private void Awake() {
        navMeshAgent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        // Get visibility box and disable it immediately jtbs because only it's values are needed
        m_visBox = GetComponent<BoxCollider>();
        m_visBox.enabled = false;

        poseAnimationHashes = new int[poseAnimations.Length];
        for (int i = 0; i < poseAnimations.Length; i++)
            poseAnimationHashes[i] = Animator.StringToHash(poseAnimations[i]);
    }

    private void Start() {
        playerCamera = Player.Instance.playerCamera;
        playerTransform = Player.Instance.transform;
        roamTimer = ROAM_INTERVAL;

        // Hard coded to be 5-15 seconds because I'm locked tf in
        m_idleCraekWaitTime = Random.Range(MIN_CREAK_TIME, MAX_CREAK_TIME - 1);

        // TODO: On start, set up the chosen model based on the settings

        InvokeRepeating(nameof(CheckForDoors), doorCheckInterval, doorCheckInterval);
        InvokeRepeating(nameof(PlayRandomPose), 0.05f, 0.05f);
    }

    private void Update() {
        visibilityTimer -= Time.deltaTime;
        if (visibilityTimer <= 0f) {
            CheckPlayerVisibility();
            visibilityTimer = visibilityCheckInterval;
        }

        HandleHorrorSoundReset();
        HandleMoving();
        HandleIdleCreaks();

        if (hasTarget && !Player.Instance.isDead) AttemptToKillPlayer();
    }

    private void OnDestroy() {
        MusicManager music = MusicManager.Instance;
        if (music != null) music.ReleaseChaseTrack(this);

        EntitySystem system = EntitySystem.Instance;
        if (system == null) return;

        Entity entity = system.cached173Entity;
        if (entity == null) return;

        if (hasTarget) entity.chasingPlayer = false;
        system.UnregisterEntity(entity, gameObject);
    }

    #endregion

    #region Movement Control

    private void HandleMoving() {
        if (isVisibleByPlayer || isVisibleByAnyNPC) {
            if (!Player.isBlinking) {
                movementSource.SetActive(false);
                StopCompletely();
                return;
            }
        }

        if (hasTarget && target != null) {
            if (target == null || ShouldAbandonTarget()) {
                AbandonTarget();
                return;
            }

            float currentChaseSpeed = GetChaseSpeed();
            navMeshAgent.speed = currentChaseSpeed;
            navMeshAgent.acceleration = currentChaseSpeed;
            SetDestinationIfChanged(target.position);

            // Force look at the target since nav mesh turning is too slow
            // Taken from the intro sequence since transform.LookAt() was causing problems
            Vector3 targetPos = target.position;
            targetPos.y = transform.position.y;
            transform.LookAt(targetPos, Vector3.up);
        }
        else {
            navMeshAgent.speed = ROAM_SPEED;
            navMeshAgent.acceleration = ROAM_SPEED;
            Roam();
        }

        movementSource.SetActive(alreadySeenByPlayer && navMeshAgent.velocity.sqrMagnitude > 0.2f);
    }

    private float GetChaseSpeed() {
        float speed = CHASE_SPEED;

        speed *= Session.Difficulty + 1;

        // Warning: Makes this mf mega dangerous on Euclid and Keter
        if (Player.isBlinking) {
            switch (Session.Difficulty) {
                case 0:
                    speed *= 2.7f;
                    break;
                case 1:
                    speed *= 2;
                    break;
                case 2:
                    speed *= 1.3f;
                    break;
            }
        }

        return speed;
    }

    private void SetDestinationIfChanged(Vector3 destination) {
        if ((navMeshAgent.hasPath || navMeshAgent.pathPending) &&
            (destination - lastRequestedDestination).sqrMagnitude < REPATH_DISTANCE_SQR) return;

        lastRequestedDestination = destination;
        navMeshAgent.SetDestination(destination);
    }

    private void StopCompletely() {
        if (!navMeshAgent.hasPath) return;
        navMeshAgent.ResetPath();
        navMeshAgent.velocity = Vector3.zero;
    }
    #endregion

    #region Target Abandonment

    private bool ShouldAbandonTarget() {
        if (target == null) return true;
        return Vector3.Distance(transform.position, target.position) > maxTargetDistance;
    }

    public void AbandonTarget() {
        target = null;
        hasTarget = false;
        alreadySeenByPlayer = false;
        hasPlayedDistanceHorrorSound = false;
        currentDoorBang = 0;

        MusicManager music = MusicManager.Instance;
        if (music != null) music.ReleaseChaseTrack(this);

        if (navMeshAgent.isOnNavMesh) navMeshAgent.ResetPath();
        movementSource.SetActive(false);
        if (tensionEmitter != null) tensionEmitter.Stop();

        EntitySystem system = EntitySystem.Instance;
        if (system != null && system.cached173Entity != null)
            system.cached173Entity.chasingPlayer = false;
    }

    #endregion

    #region Free Roaming

    private void Roam() {
        roamTimer -= Time.deltaTime;
        if (roamTimer <= 0f) {
            // Infrequent chance to pick the player as a free roam target based on difficulty (S-1/15, E-1/13, K-1/9)
            int pathToPlayerChance = Random.Range(0, 16 - (Session.Difficulty * 2));
            if (pathToPlayerChance == 1) roamDestination = Player.Instance.transform.position;
            else roamDestination = RevivalSessionEngine.GetRandomNavPosition(transform.position, ROAM_RADIUS);

            roamTimer = ROAM_INTERVAL;
        }

        SetDestinationIfChanged(roamDestination);
    }

    #endregion

    #region Door Hijacking

    //TODO: Revisit this later to optimize, might make door opening a modular component in the future
    private void CheckForDoors() {
        Vector3 origin = transform.position;
        int count = Physics.OverlapSphereNonAlloc(origin, DOOR_CHECK_RADIUS, doorColliders);
        Door nearestDoor = null;
        Door_Hinge nearestOfficeDoor = null;
        float minDoorSqrDist = float.MaxValue;
        float minOfficeSqrDist = float.MaxValue;

        for (int i = 0; i < count; i++) {
            Collider col = doorColliders[i];
            float sqrDist = (col.transform.position - origin).sqrMagnitude;

            if (sqrDist < minOfficeSqrDist && col.TryGetComponent(out Door_Hinge officeDoor)) {
                minOfficeSqrDist = sqrDist;
                nearestOfficeDoor = officeDoor;
            }

            if (sqrDist < minDoorSqrDist && col.TryGetComponent(out Door door)) {
                minDoorSqrDist = sqrDist;
                nearestDoor = door;
            }
        }

        // If currently hijacking an office door, always open it first try and ignore the rest
        // Will not open locked or keycard doors for balancing, but will likely introduce breaking for these too
        if (nearestOfficeDoor != null && !nearestOfficeDoor.isMoving && !nearestOfficeDoor.isOpen && !nearestOfficeDoor.requiresKeycard && !nearestOfficeDoor.locked && !isVisibleByPlayer) {
            nearestOfficeDoor.OpenDoor(true, transform);
            return;
        }

        // Randomly be able to either open the nearest door or fail to do so and bang on it a bit
        if (nearestDoor && Random.value < doorOpenChance && !nearestDoor.isOpen && !nearestDoor.requiresKeycard && !nearestDoor.isLocked && !isVisibleByPlayer && !nearestDoor.disableNPCUseage) {
            nearestDoor.OpenDoor();
            AudioManager.PlayOneShot(AudioManager.Instance.globalAudioContainer.doorOpen173, nearestDoor.transform.position);
        }
        else if (nearestDoor && !nearestDoor.isOpen && EntitySystem.Instance.cached173Entity.chasingPlayer && !isVisibleByPlayer && !nearestDoor.disableNPCUseage) {

            currentDoorBang++;

            // Difficulty is Euclid and the door was banged on 10 times during the chase, so bust it down OR
            // Difficulty is Keter and the door was banged on 5 times during the chase, so bust it down
            if (Session.Difficulty == 0 && currentDoorBang >= SAFE_DOOR_BASH_AMOUNT ||
                (Session.Difficulty == 1 && currentDoorBang >= EUCLID_DOOR_BASH_AMOUNT) ||
                (Session.Difficulty == 2 && currentDoorBang >= KETER_DOOR_BASH_AMOUNT)) {

                nearestDoor.ExplodeDoor(transform, 80);

                // Reset currentDoorBang and return to restart the count and prevent another bang from happening during the explode
                currentDoorBang = 0;
                return;
            }

            AudioManager.PlayOneShot(AudioManager.Instance.globalAudioContainer.doorBangEvent, nearestDoor.transform.position);
        }
    }

    #endregion

    #region Visibility Detection

    private void CheckPlayerVisibility() {
        bool wasVisible = isVisibleByPlayer;
        isVisibleByPlayer = !Player.isBlinking && BoxVisible();

        if (isVisibleByPlayer && !wasVisible) OnBecameVisibleToPlayer();
    }

    private void OnBecameVisibleToPlayer() {
        if (!alreadySeenByPlayer) {
            alreadySeenByPlayer = true;
            AcquireTarget(playerTransform);

            // Let the entity system know that 173 is now actively chasing the player and shouldn't be messed with
            EntitySystem.Instance.cached173Entity.chasingPlayer = true;

            // Make a request for SCP-173 chase music
            MusicManager.Instance.RequestChaseTrack(this, 1, MusicManager.MusicTrack.SCP_173, 1);

            tensionEmitter.Play();
        }

        if (horrorSoundReady) {
            PlayHorrorSound();
            horrorSoundReady = false;
        }

        AchievementHandler.GiveAchievement("achv_173");
    }

    private void AcquireTarget(Transform newTarget) {
        target = newTarget;
        hasTarget = true;
        navMeshAgent.speed = CHASE_SPEED;
    }

    public void SetVisibleByNPC(bool visible) => isVisibleByAnyNPC = visible;

    // I still fucking hate visibility detection my god this is ugly
    // Anyway it now divides the capsule coll into a grid thing to check each point individually
    // While now less threatening SCP-713 is far more reliable and accurate to what he's SUPPOSED to do
    // at the cost of this being the worst fucking script in this entire game aside from maybe map gen
    private bool BoxVisible() {
        Transform boxTransform = m_visBox.transform;
        Vector3 center = boxTransform.TransformPoint(m_visBox.center);

        Vector3 origin = playerCamera.transform.position;
        Vector3 toCenter = center - origin;
        if (toCenter.sqrMagnitude > maxVisibilityRange * maxVisibilityRange) return false;

        // Half-axes of the box in world space, slightly inset to avoid grazing the floor
        // Shit out here looking like a rotation matrix
        Vector3 half = m_visBox.size * (0.5f * 0.95f);
        Vector3 axisX = boxTransform.TransformVector(half.x, 0f, 0f);
        Vector3 axisY = boxTransform.TransformVector(0f, half.y, 0f);
        Vector3 axisZ = boxTransform.TransformVector(0f, 0f, half.z);

        // Point of the box reaching furthest into each screen edge
        GeometryUtility.CalculateFrustumPlanes(playerCamera, frustumPlanes);

        for (int i = 0; i < 4; i++) {
            Vector3 normal = frustumPlanes[i].normal;
            Vector3 edgePoint = center
                + (Vector3.Dot(normal, axisX) > 0f ? axisX : -axisX)
                + (Vector3.Dot(normal, axisY) > 0f ? axisY : -axisY)
                + (Vector3.Dot(normal, axisZ) > 0f ? axisZ : -axisZ);

            if (PointVisible(origin, edgePoint, edgePoint)) return true;
        }

        // Grid over the box surface for partial cover
        Vector3 right = Vector3.Cross(Vector3.up, toCenter).normalized;
        if (right == Vector3.zero) right = playerCamera.transform.right;

        float reach = Mathf.Abs(Vector3.Dot(right, axisX)) +
                      Mathf.Abs(Vector3.Dot(right, axisY)) +
                      Mathf.Abs(Vector3.Dot(right, axisZ));
        float paddingScale = scaryVisPadding / Mathf.Max(reach, 0.0001f);

        for (int row = 0; row < VIS_ROWS; row++) {
            Vector3 offsetY = axisY * Mathf.Lerp(-1f, 1f, row / (VIS_ROWS - 1f));

            for (int column = 0; column < VIS_COLUMS; column++) {
                Vector3 offsetX = axisX * Mathf.Lerp(-1f, 1f, column / (VIS_COLUMS - 1f));

                for (int depth = 0; depth < VIS_DEPTH; depth++) {
                    // Skip points inside the box
                    if (row > 0 && row < VIS_ROWS - 1 &&
                        column > 0 && column < VIS_COLUMS - 1 &&
                        depth > 0 && depth < VIS_DEPTH - 1) continue;

                    Vector3 offset = offsetX + offsetY + axisZ * Mathf.Lerp(-1f, 1f, depth / (VIS_DEPTH - 1f));
                    Vector3 bodyPoint = center + offset;
                    Vector3 sightPoint = bodyPoint + right * (Vector3.Dot(offset, right) * paddingScale);

                    if (PointVisible(origin, bodyPoint, sightPoint)) return true;
                }
            }
        }

        return false;
    }

    // PURPOSE: Checks if an individual point is visible. Part of the shitty vis detection
    private bool PointVisible(Vector3 origin, Vector3 bodyPoint, Vector3 sightPoint) {
        Vector3 viewport = playerCamera.WorldToViewportPoint(bodyPoint);

        if (viewport.z < playerCamera.nearClipPlane ||
            viewport.x < 0f || viewport.x > 1f ||
            viewport.y < 0f || viewport.y > 1f) return false;

        return !Physics.Linecast(origin, sightPoint, out RaycastHit hit, obstructionMask, QueryTriggerInteraction.Ignore) ||
               hit.transform.IsChildOf(transform);
    }

    #endregion

    #region Posing

    public void PlayRandomPose() {
        // Use the animator to change 173 poses
        if (poseAnimationHashes.Length == 0 || isVisibleByPlayer || animator == null) return;
        animator.Play(poseAnimationHashes[Random.Range(0, poseAnimationHashes.Length)]);
    }

    #endregion

    #region Target Killing

    private void AttemptToKillPlayer() {
        if (!hasTarget || target == null || disableKilling) return;
        float dist = Vector3.Distance(transform.position, target.position);
        if (dist <= 1.5f && !isVisibleByPlayer) {
            Player.Instance.KillPlayer(2, 0.5f, 0, "Subject D-9341. Cause of death: Fatal cervical fracture. Assumed to be attacked by SCP-173.");
            AudioManager.PlayOneShot(neckBreakSound, transform.position);
            AudioManager.PlayOneShot(AudioManager.Instance.globalAudioContainer.statueHorrorNear, transform.position);
            Destroy(gameObject);
        }
    }

    #endregion

    #region Audio

    private void HandleHorrorSoundReset() {
        if (!isVisibleByPlayer) {
            notVisibleTimer += Time.deltaTime;
            if (notVisibleTimer >= horrorSoundResetDelay) {
                horrorSoundReady = true;
            }
        }
        else {
            notVisibleTimer = 0f;
        }
    }

    private void PlayHorrorSound() {
        float dist = Vector3.Distance(transform.position, playerTransform.position);

        if (dist < HORROR_SOUND_DISTANCE_THRESHOLD) {
            AudioManager.PlayOneShot(AudioManager.Instance.globalAudioContainer.statueHorrorNear);
        }
        else {
            if (!hasPlayedDistanceHorrorSound) {
                AudioManager.PlayOneShot(AudioManager.Instance.globalAudioContainer.statueHorrorFar);
                hasPlayedDistanceHorrorSound = true;
            }
        }
    }

    // PURPOSE: Play a random creak sound every 5-15 seconds
    private void HandleIdleCreaks() {
        m_idleCreakTimer += Time.deltaTime;
        if (m_idleCreakTimer >= m_idleCraekWaitTime) {
            AudioManager.PlayOneShot(idleCreakSound, transform.position);

            m_idleCraekWaitTime = Random.Range(MIN_CREAK_TIME, MAX_CREAK_TIME - 1);
            m_idleCreakTimer = 0;
        }
    }

    #endregion
}