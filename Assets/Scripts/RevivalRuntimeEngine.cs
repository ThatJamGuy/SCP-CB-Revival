using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// PURPOSE: Main runtime script for the game. It persists throughout the ENTIRE lifecycle of the game and is responsible
// for various reusable functions across scenes. This includes high priority functions like Discord RPC, achievement handling, etc.

// I'm writing code comments at 3:22 in the morning and I have class at 11 what am I doing with my life

public class RevivalRuntimeEngine : MonoBehaviour {
    public static RevivalRuntimeEngine Instance { get; private set; }
    public static SettingsData SettingsData { get; set; }
    public static Vector3 ShakeOffset { get; private set; }

    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;

    [Header("Canvas References")]
    public GameObject achievementsScreen;
    public GameObject optionsScreen;
    public FPSDisplay fpsDisplay;

    public bool anyMenuOpen { get; private set; }

    // File name for the JSON settings file. This is where the settings are saved and loaded from
    private const string SETTINGS_FILE_NAME = "settings.json";

    private Coroutine shakeCoroutine;

    private bool developerMode;
    private float shakeIntensity;

    #region Unity Lifecycle

    private void Awake() {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        SettingsData = DataSaver.Load<SettingsData>(SETTINGS_FILE_NAME);
    }

    private void OnEnable() {
        inputActions.Enable();
    }

    private void OnDisable() {
        inputActions.Disable();
    }

    private void Start() {
        // Perform CORE setup (Scene loading)

        // Safeguard because I keep forgetting to change this manually
        if (SceneController.instance == null) developerMode = true;

        if (!developerMode) {
            SceneController.instance
                .NewTransition()
                .Load(SceneDatabase.Slots.MENU, SceneDatabase.Scenes.MENU)
                .WithOverlay()
                .Perform();
        }
    }

    #endregion

    #region Private Methods



    // Generate random shake offset for the camera shake
    private void UpdateCameraShakeOffset(float intensity) {
        Vector2 random = Random.insideUnitCircle * intensity;
        ShakeOffset = new Vector3(random.x, random.y, 0f);
    }

    #endregion

    #region Private Coroutines

    private IEnumerator CameraShakeRoutine(float startIntensity, float endIntensity, float duration) {
        float elapsed = 0f;
        float invDuration = duration > 0f ? 1f / duration : 0f;

        // While elapsed time is less than the duration, 
        // lerp the shake intensity from start to end and update the camera shake offset
        while (elapsed < duration) {
            shakeIntensity = Mathf.Lerp(startIntensity, endIntensity, elapsed * invDuration);
            UpdateCameraShakeOffset(shakeIntensity);
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Fade out
        const float fadeDuration = 0.5f;
        const float invFade = 1f / fadeDuration;
        float startShake = shakeIntensity;
        elapsed = 0f;

        // While elapsed time is less than the fade duration,
        // lerp the shake intensity from the current shake intensity to 0 and update the camera shake offset
        while (elapsed < fadeDuration) {
            shakeIntensity = Mathf.Lerp(startShake, 0f, elapsed * invFade);
            UpdateCameraShakeOffset(shakeIntensity);
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Reset these Johns
        shakeIntensity = 0f;
        ShakeOffset = Vector3.zero;
        shakeCoroutine = null;
    }

    #endregion

    // Gets an action for a given map. Called from external scripts
    public InputAction GetAction(string mapName, string actionName) {
        var action = inputActions.FindActionMap(mapName)?.FindAction(actionName);

        if (action == null) Debug.LogWarning($"Action {actionName} not found in Map {mapName}.");
        return action;
    }

    public static void SaveSettingsData() => DataSaver.Save<SettingsData>(SettingsData, SETTINGS_FILE_NAME);

    public void ShakeCamera(float startIntensity, float endIntensity, float duration) {
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(CameraShakeRoutine(startIntensity, endIntensity, duration));
    }

    //TODO: Maybe change the name of these laters since it's not actually toggling anything
    public static void ToggleAchievementsMenu(bool active) {
        Instance.achievementsScreen.SetActive(active);
        Instance.anyMenuOpen = active;
    }

    public static void ToggleOptionsMenu(bool active) {
        Instance.optionsScreen.SetActive(active);
        Instance.anyMenuOpen = active;
    }
}