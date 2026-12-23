using AOT;
using FMOD.Studio;
using FMODUnity;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

public class EVNT_PostBreach : MonoBehaviour {
    [SerializeField] private EventReference alarm2;
    [SerializeField] private EventReference alarm2SkipIntro;
    [SerializeField] private EventReference commotionEvent;

    private readonly Queue<string> markerQueue = new Queue<string>();

    private EventInstance eventInstance;
    private GCHandle callbackHandle;

    // always set this 1 less than the ammount of commotion sounds
    private const int MAX_COMMOTION_INDEX = 41;

    private float m_elapsedCommotionTime;
    private int m_currentCommotionIndex = 100; // Forcing this really high so that I can force it to 0 later
                                               // Prevents it from playing all the commotions when loading a game

    private void OnDisable() {
        if (eventInstance.isValid()) {
            eventInstance.setUserData(IntPtr.Zero);
            eventInstance.setCallback(null);

            eventInstance.stop(STOP_MODE.IMMEDIATE);
            eventInstance.release();
            eventInstance.clearHandle();
        }

        if (callbackHandle.IsAllocated)
            callbackHandle.Free();
    }

    private void Update() {
        lock (markerQueue) {
            while (markerQueue.Count > 0)
                HandleMarker(markerQueue.Dequeue());
        }

        // Play a commotion sound once every 10 seconds
        // Uses the scatterer but it's kind of a weird implementation
        // cuz idk if you can get scatters to progress through each
        // sound until it's gone through all in which it stops
        if (m_currentCommotionIndex > MAX_COMMOTION_INDEX || AudioManager.Instance == null) return;

        m_elapsedCommotionTime += Time.deltaTime;
        if (m_elapsedCommotionTime >= 10) {
            AudioManager.PlayOneShot(commotionEvent);
            m_currentCommotionIndex++;
            m_elapsedCommotionTime = 0;
        }
    }

    private void EnqueueMarker(string marker) {
        lock (markerQueue)
            markerQueue.Enqueue(marker);
    }

    public void TriggerPostBreachEvent(bool skipIntro = false) {
        RPCHandler.SetDiscordRPC("Roaming the facility");
        RevivalSessionEngine.SetZone(1, true, false); // Set zone to LCZ, ignoring the music because look down VVV
        MusicManager.Instance.SetTrack(MusicManager.MusicTrack.Breach);

        if (!skipIntro) eventInstance = RuntimeManager.CreateInstance(alarm2);
        else eventInstance = RuntimeManager.CreateInstance(alarm2SkipIntro);

        // Since the player started a new game I can now force this to 0 to play commotion
        m_currentCommotionIndex = 0;

        callbackHandle = GCHandle.Alloc(this);
        eventInstance.setUserData(GCHandle.ToIntPtr(callbackHandle));
        eventInstance.setCallback(EventCallback, EVENT_CALLBACK_TYPE.TIMELINE_MARKER);

        eventInstance.start();
    }

    public void ShakeCameraLarge() {
        RevivalRuntimeEngine.Instance.ShakeCamera(0.3f, 0, 5);
    }

    public void ShakeCameraSmall() {
        RevivalRuntimeEngine.Instance.ShakeCamera(0.04f, 0, 2);
    }

    public void ChangeMusicToLCZ() {
        RevivalSessionEngine.SetGlobalAudioBasedOnZone();
    }

    private void HandleMarker(string marker) {
        switch (marker) {
            case "Shake_Large":
                ShakeCameraLarge();
                break;
            case "Shake_Small":
                ShakeCameraSmall();
                break;
            case "Music_LCZ":
                ChangeMusicToLCZ();
                break;
        }
    }

    [MonoPInvokeCallback(typeof(EVENT_CALLBACK))]
    static FMOD.RESULT EventCallback(EVENT_CALLBACK_TYPE type, IntPtr instancePtr, IntPtr parameterPtr) {
        if (type != EVENT_CALLBACK_TYPE.TIMELINE_MARKER)
            return FMOD.RESULT.OK;

        var marker = (TIMELINE_MARKER_PROPERTIES)
            Marshal.PtrToStructure(parameterPtr,
            typeof(TIMELINE_MARKER_PROPERTIES));

        string markerName = marker.name;

        EventInstance instance = new EventInstance(instancePtr);

        instance.getUserData(out IntPtr userData);

        if (userData != IntPtr.Zero) {
            var handle = GCHandle.FromIntPtr(userData);
            var evt = handle.Target as EVNT_PostBreach;
            evt.EnqueueMarker(markerName);
        }

        return FMOD.RESULT.OK;
    }
}