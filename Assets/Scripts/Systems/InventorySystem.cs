using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Inventory system script to handle the current items in the inventory and communicate with other scripts needing access to inventory values
/// </summary>
public class InventorySystem : MonoBehaviour, ISaveable {
    public static InventorySystem Instance { get; private set; }

    [SerializeField] private MenuManager menuManager;

    [SerializeField] private GameObject inventoryItemTemplate;
    [SerializeField] private GameObject[] inventorySlotObjects;

    [Header("Inventory States")]
    public ItemData currentlyHeldItem;
    public List<ItemData> currentWornItems = new List<ItemData>(10);

    [Header("UI Things")]
    [SerializeField] private Image itemDisplay;
    [SerializeField] private Image documentDisplay;

    [Header("Debug")]
    public ItemData[] itemDataList;

    public Camera playerCamera;
    private Dictionary<string, ItemData> itemDataLookup;
    private InventorySlot[] slots;
    private SaveData saveData;
    private InputAction unequipItemAction;

    #region Unity Lifecycle

    private void Awake() {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;

        // Validate the itemDataLookup and yell at me if there is a duplicate item id
        itemDataLookup = new Dictionary<string, ItemData>(itemDataList.Length);
        foreach (ItemData item in itemDataList) {
            if (!itemDataLookup.TryAdd(item.itemIdentifier, item)) {
                Debug.LogError($"Duplicate item identifier: {item.itemIdentifier}", item);
            }
        }

        // Initialize all the slots avaiable via their Init() method
        slots = new InventorySlot[inventorySlotObjects.Length];
        for (int i = 0; i < slots.Length; i++) {
            slots[i] = inventorySlotObjects[i].GetComponent<InventorySlot>();
            slots[i].Init(i);
        }

        SaveGameEngine.Register(this);
        saveData = SaveGameEngine.Get<SaveData>();
        unequipItemAction = RevivalRuntimeEngine.Instance.GetAction("Player", "RightClick");
    }

    private void Start() {
        LoadInventoryFromSave();
    }

    private void OnEnable() {
        if (Instance != this) return;
        unequipItemAction.performed += OnRightClick;
        unequipItemAction.Enable();
    }

    private void OnDisable() {
        if (Instance == this) unequipItemAction.performed -= OnRightClick;
    }

    private void OnDestroy() {
        if (Instance != this) return;
        SaveGameEngine.Unregister(this);
        Instance = null;
    }

    #endregion

    #region Private Methods

    private GameObject CheckForEmptySlots() {
        // For every slot in the inventorySlotObjects array...
        foreach (GameObject slot in inventorySlotObjects) {
            // If the child count is 2 (Only the outlines) then return the current slot as available
            if (slot.transform.childCount == 2) return slot;
        }

        // Otherwise return null because the slot has something
        return null;
    }

    // The new replacement to CreateItemInSlot() by initializing the item via the item itself instead of here
    private void CreateItem(int index, ItemData itemData) {
        InventoryItem item = Instantiate(inventoryItemTemplate, slots[index].transform).GetComponent<InventoryItem>();
        item.Init(itemData);
        item.invSlot = slots[index];
        slots[index].itemInSlot = item;
    }

    private void OnRightClick(InputAction.CallbackContext context) => UnequipCurrentItem();

    private void RemoveWornAt(int index, bool notify) {
        WearableBehavior wearable = (WearableBehavior)currentWornItems[index].itemBehavior;
        currentWornItems.RemoveAt(index);
        wearable.SetWorn(false);
        if (notify) wearable.OnPlayerRemoved();
    }

    // TODO: MOVE THIS SOMEWHERE ELSE LATER
    // Maybe a player status effects script or something because this is a terrible place to manage stamina
    private void RefreshStamina() {
        if (Player.Instance == null) return;

        float finalAmount = 0;

        for (int i = 0; i < currentWornItems.Count; i++)
            finalAmount += ((WearableBehavior)currentWornItems[i].itemBehavior).staminaModifier;

        Player.Instance.staminaDepletionModifier = finalAmount;
    }

    #endregion

    #region Public Methods

    public void AddItemToInventory(string itemIdentifier, int amount = 1) {
        // Dawg you just tried to add an item that doesn't exist internally, do better
        if (!itemDataLookup.TryGetValue(itemIdentifier, out ItemData itemData)) {
            Debug.LogWarning($"Unknown item identifier: {itemIdentifier}");
            return;
        }

        int index = 0;
        for (int added = 0; added < amount; added++) {
            while (index < slots.Length && slots[index].itemInSlot != null) index++;

            if (index == slots.Length) {
                RevivalSessionEngine.Instance.NotifyPlayer("You cannot pick up any more items.");
                return;
            }

            CreateItem(index, itemData);
        }
    }

    public void RemoveItemFromInventory(string itemIdentifier, bool alsoSpawnItemInWorld) {
        for (int i = 0; i < slots.Length; i++) {
            InventoryItem item = slots[i].itemInSlot;
            if (item == null || item.itemData.itemIdentifier != itemIdentifier) continue;

            RemoveAt(i, alsoSpawnItemInWorld);
            return;
        }
    }

    public void RemoveAt(int index, bool alsoSpawnItemInWorld) {
        InventoryItem item = slots[index].itemInSlot;
        if (item == null) return;

        ItemData data = item.itemData;
        slots[index].itemInSlot = null;
        Destroy(item.gameObject);

        // Only take it off the player if that was the last copy of it
        if (!HasItem(data.itemIdentifier)) {
            if (currentlyHeldItem == data) UnequipCurrentItem();

            int wornIndex = currentWornItems.IndexOf(data);
            if (wornIndex >= 0) {
                RemoveWornAt(wornIndex, true);
                RefreshStamina();
            }
        }

        if (alsoSpawnItemInWorld) DebugSpawnItem(data.itemIdentifier);
    }

    public void MoveItem(int from, int to) {
        InventoryItem item = slots[from].itemInSlot;
        if (item == null || slots[to].itemInSlot != null) return;

        slots[from].itemInSlot = null;
        slots[to].itemInSlot = item;
        item.invSlot = slots[to];
    }

    public void ToggleWearable(ItemData item) {
        if (item.itemBehavior is not WearableBehavior wearable) return;

        int wornIndex = currentWornItems.IndexOf(item);

        if (wornIndex >= 0) RemoveWornAt(wornIndex, true);
        else {
            // Swap out anything already occupying the same body slot
            for (int i = currentWornItems.Count - 1; i >= 0; i--) {
                if (((WearableBehavior)currentWornItems[i].itemBehavior).slot == wearable.slot) {
                    RemoveAt(i, false);
                }
            }

            currentWornItems.Add(item);
            wearable.SetWorn(true);
            wearable.OnPlayerEquipped();
        }
    }

    public void CloseInventory() {
        InventoryItem.CancelDrag();
        RevivalSessionEngine.ResumeGame();
        menuManager.ToggleMenu(1, false);
    }

    #endregion

    #region Public Extras

    // In each slot check for the given itemIdentifier and add 1 to the count if it finds one
    // Returns the final count
    public int GetItemCount(string itemIdentifier) {
        int count = 0;

        for (int i = 0; i < slots.Length; i++) {
            InventoryItem item = slots[i].itemInSlot;
            if (item != null && item.itemData.itemIdentifier == itemIdentifier) count++;
        }

        return count;
    }

    // In each slot check for the given itemIdentifier and return true if it finds it, false if it doesn't for all slots
    public bool HasItem(string itemIdentifier) {
        for (int i = 0; i < slots.Length; i++) {
            InventoryItem item = slots[i].itemInSlot;
            if (item != null && item.itemData.itemIdentifier == itemIdentifier) return true;
        }

        return false;
    }

    // For each slot check if it has an item in there
    // Return false if it doesn't and true if all slots have an item 
    public bool IsFull() {
        for (int i = 0; i < slots.Length; i++) {
            if (slots[i].itemInSlot == null) return false;
        }

        return true;
    }

    public bool IsWorn(ItemData item) => currentWornItems.Contains(item);

    #endregion

    #region Debug Methods

    public void DebugListItems() => Debug.Log(string.Join(", ", itemDataLookup.Keys));

    public void DebugSpawnItem(string itemIdentifier, bool viaConsole = false) {
        if (!itemDataLookup.TryGetValue(itemIdentifier, out ItemData item)) {
            Debug.LogWarning("An item with that identifier was not found.");
            return;
        }

        if (viaConsole) Debug.Log($"<color=#00ffff>Spawned item: {itemIdentifier}</color>");

        Transform cam = playerCamera.transform;
        Instantiate(item.itemWorldPrefab, cam.position + cam.forward * 0.7f, Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0));
    }

    #endregion

    #region Equipment Methods

    public void EquipItem(ItemData itemToEquip) {
        currentlyHeldItem = itemToEquip == currentlyHeldItem ? null : itemToEquip;
        UpdateDisplay();
    }

    public void UnequipCurrentItem() {
        if (currentlyHeldItem == null) return;

        AudioManager.PlayOneShot(currentlyHeldItem.useItemSound);
        currentlyHeldItem = null;
        UpdateDisplay();
    }

    public void UpdateDisplay() {
        bool isKey = currentlyHeldItem != null && currentlyHeldItem.chosenBehavior == PresetBehavior.Key;
        bool isDoc = currentlyHeldItem != null && currentlyHeldItem.chosenBehavior == PresetBehavior.Document;

        if (isKey) itemDisplay.sprite = currentlyHeldItem.itemInventoryIcon;
        if (isDoc) documentDisplay.sprite = currentlyHeldItem.documentDisplaySprite;

        itemDisplay.gameObject.SetActive(isKey);
        documentDisplay.gameObject.SetActive(isDoc);
    }

    #endregion

    #region Saving

    public void PrepareSaveableValues() {
        string[] slotItems = new string[slots.Length];
        for (int i = 0; i < slots.Length; i++) {
            InventoryItem item = slots[i].itemInSlot;
            slotItems[i] = item != null ? item.itemData.itemIdentifier : string.Empty;
        }

        string[] wornItems = new string[currentWornItems.Count];
        for (int i = 0; i < wornItems.Length; i++) {
            wornItems[i] = currentWornItems[i].itemIdentifier;
        }

        saveData.slotItems = slotItems;
        saveData.wornItems = wornItems;
    }

    private void LoadInventoryFromSave() {
        Player.wearingGasMask = false;
        Player.wearing714 = false;
        currentWornItems.Clear();

        string[] slotItems = saveData.slotItems ?? Array.Empty<string>();
        int count = Mathf.Min(slotItems.Length, slots.Length);

        for (int i = 0; i < count; i++) {
            string id = slotItems[i];

            if (!string.IsNullOrEmpty(id) && slots[i].itemInSlot == null && itemDataLookup.TryGetValue(id, out ItemData item)) {
                CreateItem(i, item);
            }
        }
    }

    #endregion
}