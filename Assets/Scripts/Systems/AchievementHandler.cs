using FMODUnity;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[System.Serializable]
public class AchievementFile {
    public string[] obtainedAchievementIDs;
}

public class AchievementHandler : MonoBehaviour {
    public static AchievementHandler Instance { get; private set; }
    public static UnityEvent OnAchivementRecieved = new UnityEvent();
    public static int TotalAchievements { get; private set; }

    [Header("References")]
    [SerializeField] private AchievementData[] achievements;
    [SerializeField] private EventReference unlockSound;
    [SerializeField] private GameObject achievementItemPrefab;
    [SerializeField] private Transform achievementContainer;

    // Obtained achievement names and the amount of them the player has
    private static readonly HashSet<string> s_obtainedAchievementNames = new HashSet<string>();
    public static int ObtainedAchievementsCount => s_obtainedAchievementNames.Count;

    private const string ACHV_FILE_NAME = "achievements.json";

    private AchievementFile m_achvFileData;
    private GameObject m_currentAchvItem = null;

    #region Unity Lifecycle

    private void Awake() {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private void Start() {
        m_achvFileData = DataSaver.Load<AchievementFile>(ACHV_FILE_NAME);
        TotalAchievements = achievements.Length;

        // Fill the obtainedAchievementNames hashset with achievement names from the achievements file
        if (m_achvFileData?.obtainedAchievementIDs != null) {
            foreach (string achievementID in m_achvFileData.obtainedAchievementIDs) {
                if (!string.IsNullOrEmpty(achievementID)) s_obtainedAchievementNames.Add(achievementID);
            }
        }

        // Create the visual representations of each achievement and assign it's data accordingly
        foreach (AchievementData achievementData in achievements) {
            m_currentAchvItem = Instantiate(achievementItemPrefab, achievementContainer);
            m_currentAchvItem.GetComponent<AchivementDisplay>().DisplayAchievementValues(achievementData);
        }
    }

    #endregion

    private void SaveAchievementsToFile() {
        string[] achvNames = new string[s_obtainedAchievementNames.Count];
        s_obtainedAchievementNames.CopyTo(achvNames);

        m_achvFileData = new AchievementFile { obtainedAchievementIDs = achvNames };
        DataSaver.Save(m_achvFileData, ACHV_FILE_NAME);
    }

    public static bool AchievementIsUnlocked(string achvIdentifier) {
        if (s_obtainedAchievementNames.Contains(achvIdentifier)) return true;
        else return false;
    }

    public void GiveAchievementStandard(string achvIdentifier) {
        // already have the achievement, return OR console is enabled, return
        if (s_obtainedAchievementNames.Contains(achvIdentifier) || achievements.Length < 0) return;
        if (RevivalRuntimeEngine.SettingsData.consoleEnabled) return;

        foreach (AchievementData achvData in achievements) {
            if (achvData.achievementIdentifier != achvIdentifier) continue;

            s_obtainedAchievementNames.Add(achvData.achievementIdentifier);
            SaveAchievementsToFile();

            CanvasInstance.Instance.achievementName.text = achvData.achievementName;
            CanvasInstance.Instance.achievementDesc.text = achvData.achievementDescription;
            CanvasInstance.Instance.achievementIcon.sprite = achvData.achievementIcon;

            // TODO: Set things up so that would be subscribers to the achievement giving
            // should do that instead, so I.E. HUD element, the eventual steamworks refresh, etc.
            CanvasInstance.Instance.HUD_AchievementPopup.Play("HUD_AchievementPopup");

            AudioManager.PlayOneShot(unlockSound, transform.position);

            return;
        }

        Debug.LogWarning($"No achievement found with name: {achvIdentifier}");
    }

    // Made a separate static method to make calling this just a few chars shorter :)
    // (also so I don't have to make everything public and type Instance. a million times)
    public static void GiveAchievement(string achvIdentifier) {
        Instance.GiveAchievementStandard(achvIdentifier);
    }
}