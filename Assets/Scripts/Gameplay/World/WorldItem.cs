using EditorAttributes;
using FMODUnity;
using UnityEngine;
using UnityEngine.Events;

[AddComponentMenu("SCP:CBR/World Item")]
public class WorldItem : MonoBehaviour, IInteractable {
    public ItemData associatedItemData;
    [SerializeField] private EventReference pickupSound;

    [SerializeField] private bool giveAchievementOnPickup;
    [SerializeField, ShowField(nameof(giveAchievementOnPickup))] private string achievementId;

    public UnityEvent OnItemPickedUp;

    public void Interact(PlayerInteraction playerInteraction) {
        if (!InventorySystem.Instance || InventorySystem.Instance.IsFull()) {
            RevivalSessionEngine.Instance.NotifyPlayer("You cannot pick up any more items.");
            return;
        }

        InventorySystem.Instance.AddItemToInventory(associatedItemData.itemIdentifier);
        AudioManager.PlayOneShot(pickupSound, transform.position);

        if (giveAchievementOnPickup) RevivalRuntimeEngine.Instance.GiveAchievement(achievementId);

        OnItemPickedUp?.Invoke();

        Destroy(gameObject);
    }
}