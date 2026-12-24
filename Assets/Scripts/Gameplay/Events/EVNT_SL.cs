using FMODUnity;
using UnityEngine;

public class EVNT_SL : MonoBehaviour {
    [SerializeField] private Door downDoor;
    [SerializeField] private Door upDoor;
    [SerializeField] private Transform temp049Spawn;
    [SerializeField] private EventReference taskComplete;

    public void ChangeMusicToSL() {
        // If the players is being chased or the music is already playing then don't change it
        if (EntitySystem.AnyEntityChasingPlayer() || MusicManager.Instance.CurrentTrack == 5) return;

        MusicManager.Instance.SetTrack(MusicManager.MusicTrack.SL);
    }

    public void ChangeMusicToLCZ() {
        RevivalSessionEngine.SetGlobalAudioBasedOnZone();
    }

    public void DisableLCZLockdown() {
        Session.LCZUnlocked = true;
        MusicManager.Instance.StopAllMusic();
        AudioManager.PlayOneShot(taskComplete);

        downDoor.OpenDoor();
        upDoor.CloseDoor();

        // TODO: Maybe put an event here that things can sub to?
        // Would have to make it work with the save system...
    }

    // To be called via OnOpening on upDoorNew for the temp 049 spawn scare
    public void TempSpawn049() {
        if (Session.Event049Triggered || !Session.LCZUnlocked) return;

        //EntitySystem.Instance.SpawnEntity(EntitySystem.Instance.cached173Entity, temp049Spawn);
        //EntitySystem.Instance.SpawnEntity(EntitySystem.Instance.cached049Entity, temp049Spawn);
        //EntitySystem.Instance.cached049Entity.disabled = false;

        upDoor.isBroken = true;
        downDoor.isBroken = true;

        Session.Event049Triggered = true;
    }

    // Method called from external sources! Disables lockdown and enables SCP-049 spawning
    public static void DisableLCZLockdownViaCMD() {
        if (Session.LCZUnlocked == false) {
            Session.LCZUnlocked = true;
            Session.Event049Triggered = true;
            //EntitySystem.Instance.cached049Entity.disabled = false;
            Debug.Log("<color=#00ffff>Light Containment Zone lockdown has been lifted.</color>");
        }
    }
}