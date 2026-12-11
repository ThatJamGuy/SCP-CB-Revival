using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct DoorSaveEntry {
    public int id;
    public bool isOpen;
    public bool isBroken;
    public bool isBusted;
    public Vector3 part1Pos;
    public Quaternion part1Rot;
    public Vector3 part2Pos;
    public Quaternion part2Rot;
}

[Serializable]
public class SaveData {
    public string saveName;
    public string mapSeed;
    public string createdUTC;
    public string version;

    public string[] slotItems = new string[0]; // FOR INV: One entry per slot, null for empty slot
    public string[] wornItems;

    public int difficulty;
    public int currentZone;

    public bool skipIntro;
    public bool introCompleted;
    public bool lczUnlocked;
    public bool event049Triggered;
    public bool enteredNukeRoom;
    public bool hasPosition;

    public Vector3 position;

    // Doors
    public List<DoorSaveEntry> doors = new List<DoorSaveEntry>();
    [NonSerialized] private Dictionary<int, int> doorLookup;

    private void BuildDoorLookup() {
        if (doorLookup != null) return;
        if (doors == null) doors = new List<DoorSaveEntry>();

        doorLookup = new Dictionary<int, int>(doors.Count + 16);
        for (int i = 0; i < doors.Count; i++) doorLookup[doors[i].id] = i;
    }

    public bool TryGetDoor(int id, out DoorSaveEntry entry) {
        BuildDoorLookup();
        if (doorLookup.TryGetValue(id, out int index)) {
            entry = doors[index];
            return true;
        }

        entry = default;
        return false;
    }

    public void SetDoor(in DoorSaveEntry entry, bool isDefaultState) {
        BuildDoorLookup();
        if (doorLookup.TryGetValue(entry.id, out int index)) {
            doors[index] = entry;
        } else if (!isDefaultState) {
            doorLookup[entry.id] = doors.Count;
            doors.Add(entry);
        }
    }
}