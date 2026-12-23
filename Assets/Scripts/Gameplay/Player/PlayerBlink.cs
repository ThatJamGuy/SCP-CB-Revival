using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerBlink : MonoBehaviour {
    [Header("Blink Status")]
    [Range(0, 1)] public float currentBlink = 1f;

    [Header("Blink Settings")]
    [SerializeField] private float blinkDrainRate = 0.07f;
    [SerializeField] private float blinkOverlayDuration = 0.2f;

    private InputAction blinkAction;

    private float blinkTimeElapsed;

    #region Unity Lifecycle

    private void OnEnable() {
        blinkAction = RevivalRuntimeEngine.Instance.GetAction("Player", "Blink");
    }

    private void Update() {
        // Adding this to finally fix blinking when a menu is open
        if (MenuManager.Instance.anyMenuCurrentlyOpen) return;

        // Detect manual blink
        if (blinkAction.WasPressedThisFrame()) {
            currentBlink = 0;
        }

        // Handle blink logic and visual overlay when currentBlink is 0
        if (currentBlink == 0) {
            Player.isBlinking = true;
            CanvasInstance.Instance.blinkOverlay.SetActive(true);

            blinkTimeElapsed += Time.deltaTime;

            if (blinkTimeElapsed >= blinkOverlayDuration) {
                Player.isBlinking = false;
                CanvasInstance.Instance.blinkOverlay.SetActive(false);
                currentBlink = 1f;
                blinkTimeElapsed = 0;
            }
        }

        // Handle blink draining
        float finalDrainRate = blinkDrainRate * (1f + Player.Instance.blinkDepletionModifier);
        currentBlink = Mathf.MoveTowards(currentBlink, 0f, finalDrainRate * Time.deltaTime);

        CanvasInstance.Instance.BlinkSlider.value = currentBlink;
    }

    #endregion
}