using UnityEngine;
using UnityEngine.EventSystems;

public class InventorySlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IDropHandler {
    public int slotIndex { get; private set; }
    public InventoryItem itemInSlot { get; set; }

    private GameObject slotOutline;
    //private GameObject equippedItemOutline;

    #region Unity Lifecycle

    private void Awake() {
        // Automatically get the various outlines on startup to make things easier
        //equippedItemOutline = transform.GetChild(0).gameObject;
        slotOutline = transform.GetChild(1).gameObject;
    }

    private void OnEnable() {
        slotOutline.SetActive(false);
    }

    #endregion

    #region Public Methods

    public void Init(int index) {
        slotIndex = index;
    }

    public void OnPointerEnter(PointerEventData eventData) {
        slotOutline.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData) {
        slotOutline.SetActive(false);
    }

    public void OnDrop(PointerEventData eventData) {
        InventoryItem dragged = InventoryItem.itemBeingDragged;
        if (dragged == null) return;

        // Finding it's way on top of a slot means it should in fact not be tossed into the world
        dragged.dropHandled = true;

        if (dragged.invSlot == this) return;

        if (itemInSlot == null) InventorySystem.Instance.MoveItem(dragged.invSlot.slotIndex, slotIndex);
        else RevivalSessionEngine.Instance.NotifyPlayer("You cannot combine these two items.");
    }

    #endregion
}