using FMOD.Studio;
using FMODUnity;
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Globally accessible class to play One-Shots and manage some other base audio things like volume
/// </summary>
public class AudioManager : MonoBehaviour {
    public static AudioManager Instance { get; private set; }
    private readonly List<EventInstance> activeInstances = new();
    [SerializeField] private EventReference reverbMasterReference;
    private EventInstance reverbInstance;
    private EventInstance ambienceInstance;
    private EventReference currentAmbience;

    [Header("Volume Sliders")]
    [Range(0, 1)] public float masterVolume = 1;
    [Range(0, 1)] public float musicVolume = 1;
    [Range(0, 1)] public float sfxVolume = 1;
    [Range(0, 1)] public float voiceVolume = 1;

    [Header("Global Audio Container")]
    public GlobalAudioContainer globalAudioContainer;

    private Bus masterBus;
    private Bus musicBus;
    private Bus SFXBus;
    private Bus SFX_NoReverbBus;
    private Bus UI_SFXBus;
    private Bus voiceBus;

    #region Unity Lifecycle

    private void Awake() {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // Set the SFX bus to the SFX mixer channel in FMOD Studio
        masterBus = RuntimeManager.GetBus("bus:/");
        musicBus = RuntimeManager.GetBus("bus:/Music");
        SFXBus = RuntimeManager.GetBus("bus:/SFX");
        SFX_NoReverbBus = RuntimeManager.GetBus("bus:/SFX_NoReverb");
        UI_SFXBus = RuntimeManager.GetBus("bus:/SFX_UI");
        voiceBus = RuntimeManager.GetBus("bus:/Voice");

        masterVolume = RevivalRuntimeEngine.SettingsData.masterVolume;
        musicVolume = RevivalRuntimeEngine.SettingsData.musicVolume;
        sfxVolume = RevivalRuntimeEngine.SettingsData.sfxVolume;
        voiceVolume = RevivalRuntimeEngine.SettingsData.voiceVolume;

        ApplyAllVolumes();
    }

    private void Update() {
        // For each acitive instance check if it's stopped to which it will release it from memory
        activeInstances.RemoveAll(i => {
            if (!i.isValid()) return true;

            i.getPlaybackState(out var state);

            // Instance is stopped, release it
            if (state == PLAYBACK_STATE.STOPPED) {
                i.release();
                return true;
            }

            return false;
        });
    }

    #endregion

    #region Public Methods

    // Play a one-shot but automatically set to Player transform
    public static void PlayOneShot(EventReference soundToPlay) {
        EventInstance soundInstance = RuntimeManager.CreateInstance(soundToPlay); // Create a new sound instance
        if (Player.Instance != null) { soundInstance.set3DAttributes(Player.Instance.transform.position.To3DAttributes()); }
        soundInstance.start(); // Play the sound
        Instance.activeInstances.Add(soundInstance); // Add to activeInstances list to release it from memory when finished
    }

    // Play a one-shot with a single named parameter
    public static void PlayOneShot(EventReference sound, string paramName, float paramValue) {
        EventInstance soundInstance = RuntimeManager.CreateInstance(sound); // Create a new sound instance
        soundInstance.setParameterByName(paramName, paramValue); // Set the parameter defined while calling the method
        soundInstance.start(); // Play the sound
        Instance.activeInstances.Add(soundInstance); // Add to activeInstances list to release it from memory when finished
    }

    // Play a one-shot in 3D space with no parameters
    public static void PlayOneShot(EventReference soundToPlay, Vector3 position) {
        EventInstance soundInstance = RuntimeManager.CreateInstance(soundToPlay); // Create a new sound instance
        soundInstance.set3DAttributes(position.To3DAttributes()); // Make this sound play in 3D space
        soundInstance.start(); // Play the sound
        Instance.activeInstances.Add(soundInstance); // Add to activeInstances list to release it from memory when finished
    }

    // Play a one-shot in 3D space with a single named parameter
    public static void PlayOneShot(EventReference sound, Vector3 position, string paramName, float paramValue) {
        EventInstance soundInstance = RuntimeManager.CreateInstance(sound); // Create a new sound instance
        soundInstance.set3DAttributes(position.To3DAttributes()); // Make this sound play in 3D space
        soundInstance.setParameterByName(paramName, paramValue); // Set the parameter defined while calling the method
        soundInstance.start(); // Play the sound
        Instance.activeInstances.Add(soundInstance); // Add to activeInstances list to release it from memory when finished
    }

    // Check if an instance is playing any given instance already.
    public static bool IsPlayingEvent(EventInstance instance, EventReference reference) {
        if (!instance.isValid() || reference.IsNull)
            return false;

        // A stopped or stopping instance of the same event shouldn't count as "already playing".
        if (instance.getPlaybackState(out PLAYBACK_STATE state) != FMOD.RESULT.OK ||
            state == PLAYBACK_STATE.STOPPED || state == PLAYBACK_STATE.STOPPING)
            return false;

        if (instance.getDescription(out EventDescription description) != FMOD.RESULT.OK)
            return false;

        if (description.getID(out FMOD.GUID id) != FMOD.RESULT.OK)
            return false;

        return id.Equals(reference.Guid);
    }

    // Set a parameter without doing anything else
    public static void SetParameter(string name, float value) {
        RuntimeManager.StudioSystem.setParameterByName(name, value);
    }

    // Temporary method to pause/resume all the sounds, as if I remember correctly this didn't really work last time
    public void PauseAllSounds() => RuntimeManager.PauseAllEvents(true);
    public void ResumeAllSounds() => RuntimeManager.PauseAllEvents(false);

    // Pauses/Resumes all the sounds under the SFX Mixer channel in FMOD Studio
    // Pause the SFX bus and any tracked active instances
    public void PauseAllSFX() {
        SFXBus.setPaused(true);
        voiceBus.setPaused(true);

        foreach (EventInstance instance in activeInstances)
            if (instance.isValid()) instance.setPaused(true);
    }

    // Resume the SFX bus and any tracked active instances
    public void ResumeAllSFX() {
        SFXBus.setPaused(false);
        voiceBus.setPaused(false);

        foreach (EventInstance instance in activeInstances)
            if (instance.isValid()) instance.setPaused(false);
    }

    public void ApplyAllVolumes() {
        masterBus.setVolume(masterVolume);
        musicBus.setVolume(musicVolume);
        SFXBus.setVolume(sfxVolume);
        SFX_NoReverbBus.setVolume(sfxVolume);
        UI_SFXBus.setVolume(sfxVolume);
        voiceBus.setVolume(voiceVolume);
    }

    /// <summary>
    /// Updates the current GLOBAL reverb.
    /// </summary>
    public void UpdateRoom(RoomTrigger roomTrigger) {
        RoomConfig roomConfig = roomTrigger.roomConfig;

        if (!reverbInstance.isValid()) {
            reverbInstance.release();
            reverbInstance = RuntimeManager.CreateInstance(reverbMasterReference);
            reverbInstance.start();
        }

        //Update reverb
        reverbInstance.setParameterByNameWithLabel("ReverbTypes", roomConfig.reverbType.ToString());

        SetAmbience(roomConfig.ambienceSoundScape);
    }

    private void SetAmbience(EventReference ambience) {
        // Same event already playing: leave it running so there's no fade or restart
        if (ambienceInstance.isValid() && ambience.Guid.Equals(currentAmbience.Guid))
            return;

        if (ambienceInstance.isValid()) {
            ambienceInstance.stop(STOP_MODE.ALLOWFADEOUT);
            ambienceInstance.release();
            ambienceInstance = default;
        }

        currentAmbience = ambience;

        if (ambience.IsNull) return;

        ambienceInstance = RuntimeManager.CreateInstance(ambience);
        if (Player.Instance != null) { ambienceInstance.set3DAttributes(Player.Instance.transform.position.To3DAttributes()); }
        ambienceInstance.start();
    }
    #endregion
}

[Serializable]
public class GlobalAudioContainer {
    public EventReference crouchFoley;
    public EventReference chamberStingerA;
    public EventReference chamberStingerB;
    public EventReference chamberStingerC;
    public EventReference introBoomA;
    public EventReference superShoot;
    public EventReference quicksave01;
    public EventReference introVideoSound;
    public EventReference scp096Triggered;
    public EventReference scp096ChargeUp;
    public EventReference scp096KillPlayer;
    public EventReference doorOpen173;
    public EventReference statueHorrorNear;
    public EventReference statueHorrorFar;
    public EventReference legacyLightFlicker;
    public EventReference legacyTunnelBurst;
    public EventReference p90Oneshot;
    public EventReference doorExplode;
    public EventReference doorBangEvent;
    public EventReference neckBreak;
    public EventReference elevatorMoving;
}