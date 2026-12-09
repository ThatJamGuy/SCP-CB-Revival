using UnityEngine;

[CreateAssetMenu(fileName = "B_SCP-714", menuName = "SCP:CBR/Behaviors/SCP-714")]
public class ITM_714 : WearableBehavior {
    public override WearSlot slot => WearSlot.Hand;
    public override float staminaModifier => 5f;

    public override void SetWorn(bool worn) {
        Player.wearing714 = worn;
    }

    public override void OnPlayerEquipped() {
        RevivalRuntimeEngine.Instance.GiveAchievement("achv_714");
        RevivalSessionEngine.Instance.NotifyPlayer("You slipped SCP-714 onto your finger.");
    }

    public override void OnPlayerRemoved() {
        RevivalSessionEngine.Instance.NotifyPlayer("You took SCP-714 off of your finger.");
    }
}