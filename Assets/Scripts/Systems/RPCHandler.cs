using Discord.Sdk;
using System;
using UnityEngine;

// PURPOSE: Handles Rich Presence for Discord and eventually Steam
public class RPCHandler : MonoBehaviour {
    public static RPCHandler Instance { get; private set; }

    public string Details;
    public string State;

    private Client m_discordClient;

    private const ulong DISCORD_APP_ID = 1450277986178830448; // Discord app token. Hopefully leaving this here isn't a security vulernability :)
    private ulong m_startTimestamp;

    #region Unity Lifecycle

    private void Awake() {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        m_discordClient = new Client();
        m_discordClient.SetApplicationId(DISCORD_APP_ID);

        // Do some black magic shit to set the RPC timestamp to the 0:00 mark
        m_startTimestamp = (ulong)DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        UpdateDiscordRPC();
    }

    private void OnDestroy() {
        m_discordClient.ClearRichPresence();
        m_discordClient.Disconnect();
    }

    #endregion

    private void UpdateDiscordRPC() {
        Activity activity = new Activity();

        // Set the state to something like "Playing SCP - CB Revival, details, state"
        activity.SetType(ActivityTypes.Playing);
        if (!string.IsNullOrEmpty(Details)) activity.SetDetails(Details);
        if (!string.IsNullOrEmpty(State)) activity.SetState(State);

        // Set the timestamp back to 0:00 since we changed stuff
        var activityTimestamp = new ActivityTimestamps();
        activityTimestamp.SetStart(m_startTimestamp);
        activity.SetTimestamps(activityTimestamp);

        // Actually update the rich presence and run the method that prints the output to the console
        m_discordClient.UpdateRichPresence(activity, OnUpdateRichPresence);
    }

    private static void OnUpdateRichPresence(ClientResult result) {
        if (!result.Successful()) Debug.LogError("Rich presence failed: " + result.Error());
    }

    public static void SetDiscordRPC(string newDetails, string newState = "") {
        Instance.Details = newDetails;
        Instance.State = newState;
        Instance.UpdateDiscordRPC();
    }
}