using UnityEngine;

[CreateAssetMenu(fileName = "KeyBehavior", menuName = "SCP:CBR/Behaviors/Gas Mask")]
public class ITM_GasMask : WearableBehavior {
    public bool superMask;

    public override WearSlot slot => WearSlot.Head;
    public override float staminaModifier => superMask ? -0.7f : 0f;

    public override void SetWorn(bool worn) {
        Player.wearingGasMask = worn;
        CanvasInstance.Instance.gasMaskOverlay.SetActive(worn);
    }

    public override void OnPlayerEquipped() {
        if (superMask) RevivalSessionEngine.Instance.NotifyPlayer("You put on the gas mask and feel you can breathe easier.");
        else RevivalSessionEngine.Instance.NotifyPlayer("You put on the gas mask.");
    }

    public override void OnPlayerRemoved() {
        RevivalSessionEngine.Instance.NotifyPlayer("You took the gas mask off.");
    }
}