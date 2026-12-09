using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Put this John on the Runtime Engine to handle everything relating to creating/saving/loading a game state
// Each save is it's own folder for self contained niceness, each featuring JSON modules and eventually a preview image
// NOTE: CURRENTLY HAS A LOT OF COMMENTED OUT CODE THAT WILL COME BACK LATER. IT'S JUST MOVED TO USE THE SINGLE SLOT SYSTEM FOR NOW
public static class SaveGameEngine {
    private const string SAVE_ROOT_FOLDER = "Saves";
    private const string SAVE_EXTENSION = ".cbr";
    private const string TEMP_SINGLE_SLOT = "SaveFile";

    private static readonly char[] InvalidChars = Path.GetInvalidFileNameChars();
    private static readonly Dictionary<Type, object> cache = new Dictionary<Type, object>(8);
    private static readonly Dictionary<Type, string> paths = new Dictionary<Type, string>(8);
    private static readonly HashSet<ISaveable> saveables = new HashSet<ISaveable>();

    private static string slotFolder; // IE. "Saves/D-9341" (Overwritten for the temporary singleslot)

    public static bool HasActiveSave => slotFolder != null;
    public static SaveData Session => Get<SaveData>();

    // Returns true or false if the save attempt is a new game
    public static bool NewGame(string saveName, string mapSeed, int difficulty, bool skipIntro) {
        //string saveFolder = Path.Combine(SAVE_ROOT_FOLDER, ToFolderName(saveName));
        string saveFolder = Path.Combine(SAVE_ROOT_FOLDER, TEMP_SINGLE_SLOT);
        string absolutePath = Path.Combine(Application.persistentDataPath, saveFolder);

        // Wipe the old save entirely so stale modules (player, world, etc.) can't leak into the new game
        try {
            if (Directory.Exists(absolutePath)) Directory.Delete(absolutePath, true);
            Directory.CreateDirectory(absolutePath);
        } catch (IOException e) {
            Debug.LogError("Could not reset the save slot: " + e.Message);
            return false;
        }

        //if (Directory.Exists(absolutePath)) return false;
        //Directory.CreateDirectory(absolutePath);

        SetSlot(saveFolder);

        // Setup the default save file values with stuff set in the main menu config
        SaveData session = new SaveData {
            saveName = saveName,
            mapSeed = mapSeed,
            difficulty = difficulty,
            skipIntro = skipIntro,
            createdUTC = DateTime.UtcNow.ToString("o"),
            version = Application.version
        };

        cache[typeof(SaveData)] = session;
        DataSaver.Save(session, GetPath(typeof(SaveData)));
        return true;
    }

    // Makes an existing save active (If it can find it, and it will return false if it can't)
    public static bool LoadGame(string saveFolder) {
        string folder = Path.Combine(SAVE_ROOT_FOLDER, saveFolder);
        string sessionPath = Path.Combine(folder, nameof(SaveData) + SAVE_EXTENSION);

        if (!DataSaver.DataFileExists(sessionPath)) return false;

        SaveData session;
        try {
            session = DataSaver.Load<SaveData>(sessionPath);
        } catch (Exception e) {
            Debug.LogError($"Could not load save session '{saveFolder}': {e.Message}");
            return false;
        }

        if (session == null) {
            Debug.LogError($"Save session '{saveFolder}' contained no session data.");
            return false;
        }

        // Only switch slots after the session data has been read successfully
        SetSlot(folder);
        cache[typeof(SaveData)] = session;
        return true;
    }

    // Drops cached modules so the next Get<T>() rereads from disk. Keeps the slot and registered saveables
    public static void ReloadFromDisk() {
        cache.Clear();
    }

    // Extra bool for loading the temporary single slot
    public static bool LoadGame() => LoadGame(TEMP_SINGLE_SLOT);

    // List the folder names for all the existing saves, and allows each saves SessionData to be read for UI reason
    public static List<string> ListSaves() {
        List<string> result = new List<string>();
        string saveRootFolder = Path.Combine(Application.persistentDataPath, SAVE_ROOT_FOLDER);

        if (!Directory.Exists(saveRootFolder)) return result;

        string[] dirs = Directory.GetDirectories(saveRootFolder);
        for (int i = 0; i < dirs.Length; i++) result.Add(Path.GetFileName(dirs[i]));

        return result;
    }

    public static void DeleteSave(string saveFolder) {
        string absolutePath = Path.Combine(Application.persistentDataPath, SAVE_ROOT_FOLDER, saveFolder);
        if (Directory.Exists(absolutePath)) Directory.Delete(absolutePath, true);
        if (slotFolder != null && slotFolder == Path.Combine(SAVE_ROOT_FOLDER, saveFolder)) SetSlot(null);
    }

    // Is the temporary save slot currently filled by a save or nah
    public static bool HasSave() {
        return DataSaver.DataFileExists(Path.Combine(SAVE_ROOT_FOLDER, TEMP_SINGLE_SLOT, nameof(SaveData) + SAVE_EXTENSION));
    }

    // Returns the cached module data, loading it (or creating a default) on first request
    public static T Get<T>() where T : class, new() {
        Type type = typeof(T);

        if (cache.TryGetValue(type, out object obj)) return (T)obj;

        T data = DataSaver.Load<T>(GetPath(type));
        cache[type] = data;
        return data;
    }

    // Saves a single module to disk where applicable
    public static void Save<T>() where T : class, new() {
        Type type = typeof(T);
        if (cache.TryGetValue(type, out object obj)) DataSaver.Save(obj, GetPath(type));
    }

    // Asks all registered ISaveables to update their data, then writes every loaded module
    public static void SaveAll() {
        if (!HasActiveSave) {
            Debug.LogWarning("Cannot save because there is no active save slot.");
            return;
        }

        foreach (ISaveable saveable in saveables) saveable.PrepareSaveableValues();

        foreach (KeyValuePair<Type, object> pair in cache)
            DataSaver.Save(pair.Value, GetPath(pair.Key));

        CanvasInstance.Instance.HUD_QuickSave.SetTrigger("Quicksave");
        AudioManager.PlayOneShot(AudioManager.Instance.globalAudioContainer.quicksave01, Player.Instance.transform.position);
    }

    // Register a class using ISaveable to the SavegameEngine
    public static void Register(ISaveable saveable) => saveables.Add(saveable);

    // Inverse of Register as one could probably guess
    public static void Unregister(ISaveable saveable) => saveables.Remove(saveable);

    static void SetSlot(string folder) {
        slotFolder = folder;
        cache.Clear();
        paths.Clear();
        saveables.Clear();
    }

    // Builds "Saves/<slot>/<TypeName>.json" once per type per slot
    static string GetPath(Type type) {
        if (type == null) {
            Debug.LogError("SaveSystem.GetPath: type is null.");
            return null;
        }

        if (!paths.TryGetValue(type, out string path)) {
            if (string.IsNullOrEmpty(slotFolder)) {
                Debug.LogError($"SaveSystem.GetPath: slotFolder isn't set, can't build a path for {type.Name}.");
                return null;
            }

            path = Path.Combine(slotFolder, type.Name + SAVE_EXTENSION);
            paths[type] = path;
        }
        return path;
    }

    static string ToFolderName(string name) {
        char[] chars = name.ToCharArray();
        for (int i = 0; i < chars.Length; i++) {
            if (Array.IndexOf(InvalidChars, chars[i]) >= 0)
                chars[i] = '_';
        }
        return new string(chars);
    }
}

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

// Combined all the save data into one file for convenience reasons for now
// I may regret this decision later but right now it felt like the right thing to do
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

    // isDefaultState = door is closed/open exactly as it spawned and isn't broken, so there's nothing worth storing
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