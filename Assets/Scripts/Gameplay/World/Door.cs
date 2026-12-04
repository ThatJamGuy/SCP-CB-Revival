using FMODUnity;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// Script to handle doors that follow the sliding left-right movements
/// </summary>
public class Door : MonoBehaviour, ISaveable {
    public enum Axis { X, Y, Z }

    [Header("Door Settings")]
    public bool startOpen;
    public bool isOpen;
    public bool isLocked;
    public bool isBroken;
    public bool isBusted;
    public bool noBusting;
    public bool requiresKeycard;
    public bool disableNPCUseage;
    public int requiredKeyLevel;

    [SerializeField] private float openSpeed = 1.5f;
    [SerializeField] private float openDistance = 1.9f;

    [Header("Audio")]
    [SerializeField] private EventReference doorSoundEvent;

    [Header("Events")]
    public UnityEvent onDoorOpening;
    public UnityEvent onDoorClosing;
    public UnityEvent onDoorOpened;
    public UnityEvent onDoorClosed;

    [Header("Movement Settings")]
    public Axis moveAxis = Axis.X;

    [Header("Door Parts")]
    public GameObject doorPart01;
    public GameObject doorPart02;
    public OcclusionPortal occlusionPortal;

    private Coroutine moveRoutine;

    private Vector3 door01InitialPos, door02InitialPos, door01Target, door02Target;
    private Vector3 offset;

    // Some grouped vars for the save system
    private SaveData saveData;
    private int saveId;
    private bool spawnOpen;

    private bool isTransitioning;

    #region Unity Lifecycle

    private void Start() {
        // Set the initial positions for the doors so they know where to slide back to when closing
        door01InitialPos = doorPart01.transform.position;
        door02InitialPos = doorPart02.transform.position;

        offset = GetOffset(openDistance); // Determine the offset the doors will be moved by when opening
        door01Target = door01InitialPos + offset; // Determine the target position for the first door object
        door02Target = door02InitialPos - offset; // Determine the target position for the second door object

        // Restore the saved state, if there is one, before the startOpen check below
        spawnOpen = startOpen;
        DoorSaveEntry saved = default;
        bool hasSaved = false;

        if (SaveGameEngine.HasActiveSave) {
            saveData = SaveGameEngine.Session;
            saveId = ComputeSaveId();
            hasSaved = saveData.TryGetDoor(saveId, out saved);
            SaveGameEngine.Register(this);
        }

        // A broken door skips the normal open/closed setup entirely
        if (hasSaved && saved.isBusted) {
            RestoreBroken(in saved);
            return;
        }

        // If save data exists for this door, then set it's open or broken state
        if (hasSaved) {
            isBroken = saved.isBroken;
            startOpen = saved.isOpen;
        }

        // If the door is to start open, set the doors positions to the open spots and set variables
        if (!startOpen) return;
        doorPart01.transform.position = door01InitialPos + offset;
        doorPart02.transform.position = door02InitialPos - offset;
        isOpen = true;
    }

    private void OnDestroy() {
        if (saveData == null) return;
        SaveGameEngine.Unregister(this);
        WriteToSave();
    }

    #endregion

    #region Private Methods

    // Actually trigger the movement for the door, passing in targets for both doors and the onComplete event
    private void StartMove(Vector3 door1Target, Vector3 door2Target, UnityEvent onComplete) {
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        moveRoutine = StartCoroutine(MoveDoors(door1Target, door2Target, onComplete));
    }

    private IEnumerator MoveDoors(Vector3 target1, Vector3 target2, UnityEvent onComplete) {
        // Set some necessary variables
        Vector3 start1 = doorPart01.transform.position; // Starting pos for door01
        Vector3 start2 = doorPart02.transform.position; // Starting pos for door02
        float dist = Vector3.Distance(start1, target1); // Calculated distance between the start and the end
        float duration = dist / openSpeed; // Calculated movement duration
        float time = 0f; // Time elapsed

        // Immediately start playing the sound so it isn't delayed by the stuff below
        PlaySound();

        // While the elapsed time is less than the calculated curation...
        while (time < duration) {
            float factor = Mathf.SmoothStep(0, 1, time / duration);
            doorPart01.transform.position = Vector3.Lerp(start1, target1, factor);
            doorPart02.transform.position = Vector3.Lerp(start2, target2, factor);
            time += Time.deltaTime;
            yield return null;
        }

        doorPart01.transform.position = target1;
        doorPart02.transform.position = target2;
        onComplete?.Invoke();

        // Modify the occlusion portal to start culling stuff behind the door upon fully closing
        // Edit: This method seems to only work on baked occ data which proc gen doesn't have, but I'm keeping this anyway
        if (occlusionPortal != null) occlusionPortal.open = isOpen;

        moveRoutine = null;
    }

    private void PlaySound() {
        // Set the doorStateValue based on the isOpen bool. Then play the door sound passing in the doorState as param
        int doorStateValue = isOpen ? 0 : 1;
        AudioManager.PlayOneShot(doorSoundEvent, transform.position, "DoorState", doorStateValue);
    }

    private Vector3 GetOffset(float distance) {
        return moveAxis switch { // Return moveAxis, determined by the doors move axis * preset distance
            Axis.Y => transform.up * distance, // Y-Axis
            Axis.Z => transform.forward * distance, // Z-Axis
            _ => transform.right * distance, // X-Axis
        };
    }

    private void ApplyExplosionForce(GameObject part, Vector3 direction, float force) {
        part.transform.position += direction * 0.7f;
        Physics.SyncTransforms();

        Rigidbody rb = AddRigidbody(part);
        rb.AddForce(direction * force, ForceMode.Impulse);
    }

    private void DisableObstacles() {
        NavMeshObstacle obstacle1 = doorPart01.GetComponent<NavMeshObstacle>();
        NavMeshObstacle obstacle2 = doorPart02.GetComponent<NavMeshObstacle>();

        if (obstacle1 != null) obstacle1.enabled = false;
        if (obstacle2 != null) obstacle2.enabled = false;
    }

    private void RestoreBroken(in DoorSaveEntry entry) {
        isBusted = true;
        isOpen = entry.isOpen;

        DisableObstacles();

        doorPart01.transform.SetPositionAndRotation(entry.part1Pos, entry.part1Rot);
        doorPart02.transform.SetPositionAndRotation(entry.part2Pos, entry.part2Rot);
        Physics.SyncTransforms();

        // Adds rigidbodies manually so the parts settle naturally if they were saved mid air
        AddRigidbody(doorPart01);
        AddRigidbody(doorPart02);

        // A destroyed door shouldn't block culling, thought it hasn't even bee working so may remove later
        if (occlusionPortal != null) occlusionPortal.open = true;
    }

    private void WriteToSave() {
        // If the parts are already gone (teardown order), keep whatever was last written
        if (isBusted && (!doorPart01 || !doorPart02)) return;

        DoorSaveEntry entry = new DoorSaveEntry {
            id = saveId,
            isOpen = isOpen,
            isBroken = isBroken,
            isBusted = isBusted
        };

        if (isBusted) {
            doorPart01.transform.GetPositionAndRotation(out entry.part1Pos, out entry.part1Rot);
            doorPart02.transform.GetPositionAndRotation(out entry.part2Pos, out entry.part2Rot);
        }

        saveData.SetDoor(in entry, !isBusted && isOpen == spawnOpen);
    }

    #endregion

    #region Private Extras

    // Deterministic for a given map seed, since doors always generate in the same place
    private int ComputeSaveId() {
        Vector3 p = transform.position;
        unchecked {
            int hash = 17;
            hash = hash * 31 + Mathf.RoundToInt(p.x * 10f);
            hash = hash * 31 + Mathf.RoundToInt(p.y * 10f);
            hash = hash * 31 + Mathf.RoundToInt(p.z * 10f);
            return hash;
        }
    }

    private Rigidbody AddRigidbody(GameObject part) {
        Rigidbody rb = part.AddComponent<Rigidbody>();

        rb.mass = 8;
        rb.isKinematic = false;
        rb.constraints = RigidbodyConstraints.None;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        return rb;
    }

    #endregion

    #region Public Methods

    public void ToggleLockState() => isLocked = !isLocked;

    public void ToggleDoorState() {
        if (isOpen) CloseDoor();
        else OpenDoor();
    }

    public void OpenDoor() {
        // If the door is already open, locked, or the move coroutine exists and is active already then do nothing
        if (isOpen || isLocked || isBroken || isBusted || moveRoutine != null || isTransitioning) return;

        isTransitioning = true;
        isOpen = true;

        // Trigger the related event and start opening the door
        onDoorOpening?.Invoke();
        StartMove(door01Target, door02Target, onDoorOpened);
        isTransitioning = false;
    }

    public void CloseDoor() {
        // If the door is not open or the move coroutine exists and is active already then do nothing
        if (!isOpen || isLocked || isBroken || isBusted || moveRoutine != null || isTransitioning) return;

        isTransitioning = true;
        isOpen = false;

        // Trigger the related event and start closing the door
        onDoorClosing?.Invoke();
        StartMove(door01InitialPos, door02InitialPos, onDoorClosed);
        isTransitioning = false;
    }

    public void ExplodeDoor(Transform explosionSource, float explosionForce) {
        if (isBroken || isBusted || noBusting || explosionSource == null) return;

        isBusted = true;

        if (moveRoutine != null) {
            StopCoroutine(moveRoutine);
            moveRoutine = null;
        }

        NavMeshObstacle obstacle1 = doorPart01.GetComponent<NavMeshObstacle>();
        NavMeshObstacle obstacle2 = doorPart02.GetComponent<NavMeshObstacle>();

        if (obstacle1 != null) obstacle1.enabled = false;
        if (obstacle2 != null) obstacle2.enabled = false;

        float side = Vector3.Dot(transform.position - explosionSource.position, transform.forward);
        Vector3 explosionDirection = side >= 0f ? transform.forward : -transform.forward;

        ApplyExplosionForce(doorPart01, explosionDirection, explosionForce);
        ApplyExplosionForce(doorPart02, explosionDirection, explosionForce);

        AudioManager.PlayOneShot(AudioManager.Instance.globalAudioContainer.doorExplode, transform.position);
    }

    public void PrepareSaveableValues() {
        if (saveData != null) WriteToSave();
    }

    #endregion
}