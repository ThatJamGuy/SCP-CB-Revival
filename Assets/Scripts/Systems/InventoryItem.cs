using PixeLadder.EasyTooltip;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventoryItem : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler {
    public static InventoryItem itemBeingDragged { get; private set; }

    public InventorySlot invSlot { get; set; }
    public bool dropHandled { get; set; }

    // Hide this to avoid confusion as it will never ever be modified before runtime
    [HideInInspector] public ItemData itemData;

    [Header("References")]
    [SerializeField] private RectTransform itemRectTransform;
    [SerializeField] private Image itemImageComponent;

    private Canvas screenCanvas;
    //private Transform itemPreDragParent;

    //private bool itemDroppedOnValidSlot;

    #region Unity Lifecycle

    private void OnDestroy() {
        if (itemBeingDragged == this) itemBeingDragged = null;
    }

    #endregion

    #region Private Methods

    private void EndDrag() {
        itemBeingDragged = null;
        itemImageComponent.raycastTarget = true;
        SnapToSlot();
    }

    private void DropItemIntoWorld() {
        InventorySystem.Instance.RemoveItemFromInventory(itemData.itemIdentifier, true);
        Destroy(gameObject);
    }

    #endregion

    #region Public Methods

    // Initial setup
    public void Init(ItemData itmData) {
        itemData = itmData;
        itemImageComponent.sprite = itmData.itemInventoryIcon;

        if (TryGetComponent(out TooltipTrigger tooltip)) {
            tooltip.Title = itmData.itemName;
            tooltip.Content = itmData.itemDescription;
        }
    }

    // Stuff to do when the player double clicks on this item, usually toggling it's equipped state + other actions
    public void OnPointerClick(PointerEventData eventData) {
        if (eventData.button != PointerEventData.InputButton.Left || eventData.clickCount != 2) return;

        ItemData data = itemData;
        bool playSound = true;

        switch (data.chosenBehavior) {
            case PresetBehavior.Key:
            case PresetBehavior.Document:
                InventorySystem.Instance.EquipItem(data);
                break;
            case PresetBehavior.Custom:
                if (data.itemBehavior != null) data.itemBehavior.OnDoubleClick(data);
                else playSound = false;
                break;
        }

        InventorySystem.Instance.CloseInventory();
        if (playSound) AudioManager.PlayOneShot(data.useItemSound);
    }

    public void OnBeginDrag(PointerEventData eventData) {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (screenCanvas == null) screenCanvas = CanvasInstance.Instance.screensCanvas;

        itemBeingDragged = this;
        dropHandled = false;
        itemImageComponent.raycastTarget = false;
        transform.SetParent(screenCanvas.transform);
    }

    // Handle the actual dragging, more or less keeping the item up with the cursor
    public void OnDrag(PointerEventData eventData) {
        if (itemBeingDragged != this) return;

        // NEW FIX: Now stays under the mouse at different resolutions :D
        itemRectTransform.anchoredPosition += eventData.delta / screenCanvas.scaleFactor;
    }

    // Stuff to do once the drag is completed. Handles slot changes, item dropping, combinations, etc.
    public void OnEndDrag(PointerEventData eventData) {
        if (itemBeingDragged != this) return;

        if (dropHandled) EndDrag();
        else {
            itemBeingDragged = null;
            InventorySystem.Instance.RemoveAt(invSlot.slotIndex, true);
        }
    }

    public void SnapToSlot() {
        transform.SetParent(invSlot.transform);
        transform.localPosition = Vector3.zero;
    }

    public static void CancelDrag() {
        if (itemBeingDragged != null) itemBeingDragged.EndDrag();
    }

    #endregion
}