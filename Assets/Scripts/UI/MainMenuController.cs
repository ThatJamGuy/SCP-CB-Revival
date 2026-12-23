using FMODUnity;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour {
    [Header("Session Setup")]
    [SerializeField] private TMP_InputField nameInputField;
    [SerializeField] private TMP_InputField seedInputField;
    [SerializeField] private Toggle[] modeToggles; // 0 - Safe, 1 - Euclid, 2 - Keter
    [SerializeField] private TextMeshProUGUI diffDesc;
    [SerializeField] private LocalizedString safeDesc, euclidDesc, keterDesc;
    [SerializeField] private Toggle skipIntroToggle;

    [Header("Menu Shakes")]
    [SerializeField] private bool enableMenuShakes;
    [SerializeField] private float minShakeTime;
    [SerializeField] private float maxShakeTime;
    [SerializeField] private EventReference bigBooms;
    [SerializeField] private GameObject shakeDebris;

    [Header("References")]
    [SerializeField] private TextMeshProUGUI versionText;
    [SerializeField] private StudioEventEmitter menuClick;
    [SerializeField] private TextMeshProUGUI loadGameText;

    private const string CHARS = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    #region Unity Lifecycle

    private void OnEnable() {
        safeDesc.StringChanged += RefreshStrings;
        euclidDesc.StringChanged += RefreshStrings;
        keterDesc.StringChanged += RefreshStrings;
    }

    private void OnDisable() {
        safeDesc.StringChanged -= RefreshStrings;
        euclidDesc.StringChanged -= RefreshStrings;
        keterDesc.StringChanged -= RefreshStrings;
    }

    private void Start() {
        MusicManager.Instance.SetTrack(MusicManager.MusicTrack.Menu);
        RPCHandler.SetDiscordRPC("In the Main Menu");
        versionText.text = "v" + Application.version;

        AutomaticallyDefineSeed();
        SetDifficulty(0);

        if (enableMenuShakes) StartCoroutine(PeriodicMenuShake());

        // Little visual cue for if a safe file is present to load into (White - Has Save, Gray - No Save)
        loadGameText.color = SaveGameEngine.HasSave() ? Color.white : new Color(0.4f, 0.4f, 0.4f);
    }

    #endregion

    #region Private Methods

    // Generate a random 5 character seed or choose a random preset seed based on the dice roll done in this method
    private void AutomaticallyDefineSeed() {
        int seedTypeChance;
        seedTypeChance = Random.Range(0, 10);

        if (seedTypeChance <= 7) {
            seedInputField.text = GenerateRandomString(5);
        }
        else {
            ProvidePresetSeed();
        }
    }

    #region Preset Seeds

    // Chooses a random preset seed and sets the seed input box to it
    private void ProvidePresetSeed() {
        string[] presetSeeds = new string[] {
            "dirtymetal",
            "scpcbr",
            "whatpumpkin",
            "radicallarry",
            "peanut",
            "anythingbutmapgen",
            "tso",
            "thatjamguy",
            "misc",
            "halflife3",
            "bucksplitter",
            "scpcb",
            "scp",
            "subscribe",
            "dzigo",
            "drsmokes",
            "shadow",
            "snoe",
            "yomama",
            "atotastic",
            "mashelux",
            "kriswithak",
            "press2place",
            "goboy",
            "krimbopple",
            "jdm",
            "bob",
            "brine",
            "nikki",
            "printer",
            "number1clerklover",
            "21kdark",
            "xtrithx",
            "snapped",
            "poppopicard",
            "jdk",
            "spaghetti",
            "leejihyeok",
            "shahir",
            "skev",
            "seer",
            "salvage",
            "simoxus",
            "smokes",
            "fathergaslight",
            "girlfriendwhen",
            "EURMisNotASequel",
            "ThereIsNoCB2",
            "jorge",
            "SomaIsAwesome",
            "OUTLAST",
            "containsnoOil",
            "YouLoveTESLAGates",
            "ValorantIsTRASH",
            "NoUlgrinIDontHaveAGFStopAsking",
            "youloveteslagates",
            "weloveteslagates",
            "Clanker Free Game",
            "Made by a human",
            "steamworks",
            "DONTBLINK"
        };

        seedInputField.text = presetSeeds[Random.Range(0, presetSeeds.Length)];
    }

    #endregion

    private void LoadSessionEnvironments() {
        SceneController.instance
            .NewTransition()
            .Load(SceneDatabase.Slots.SESSION, SceneDatabase.Scenes.SESSION)
            .Load(SceneDatabase.Slots.GAME, SceneDatabase.Scenes.GAME, setActive: true)
            .Unload(SceneDatabase.Slots.MENU)
            .WithOverlay()
            .WithClearUnusedAssets()
            .Perform();
    }

    // Hacky fix to get difficulty descriptions to update when changing langs
    private void RefreshStrings(string s) {
        SetDifficulty(0);
    }

    #endregion

    #region Private Coroutines

    // As the name implies, occasionally shakes the panoramic main menu camera for cool things and stuff reasons
    private IEnumerator PeriodicMenuShake() {
        if (!enableMenuShakes) StopCoroutine(PeriodicMenuShake());

        yield return new WaitForSeconds(Random.Range(minShakeTime, maxShakeTime));

        if (!enableMenuShakes) StopCoroutine(PeriodicMenuShake());

        shakeDebris.SetActive(true);
        RevivalRuntimeEngine.Instance.ShakeCamera(0.02f, 0f, 4);
        AudioManager.PlayOneShot(bigBooms);

        yield return new WaitForSeconds(5);

        shakeDebris.SetActive(false);

        if (enableMenuShakes) StartCoroutine(PeriodicMenuShake());
    }

    #endregion

    #region Private Utils

    // Generates a random string based on the defined length
    private static string GenerateRandomString(int stringLength) {
        StringBuilder randomString = new StringBuilder();

        for (int i = 0; i < stringLength; i++) {
            char randomChar = CHARS[Random.Range(0, CHARS.Length)];
            randomString.Append(randomChar);
        }

        return randomString.ToString();
    }

    private int GetDifficulty() {
        for (int i = 0; i < modeToggles.Length; i++)
            if (modeToggles[i].isOn) return i;

        return 1;
    }

    #endregion

    #region Public Methods

    public void StartGame() {
        if (string.IsNullOrEmpty(nameInputField.text)
            || !SaveGameEngine.NewGame(nameInputField.text, seedInputField.text,
                GetDifficulty(),
                skipIntroToggle.isOn)) return;

        LoadSessionEnvironments();
    }

    public void ContinueGame() {
        if (!SaveGameEngine.LoadGame()) return;
        GameLoader.EnterFromMenu();
    }

    public void SetDifficulty(int diff) {
        switch (diff) {
            case 0:
                modeToggles[1].SetIsOnWithoutNotify(false);
                modeToggles[2].SetIsOnWithoutNotify(false);
                diffDesc.text = safeDesc.GetLocalizedString();
                break;
            case 1:
                modeToggles[0].SetIsOnWithoutNotify(false);
                modeToggles[2].SetIsOnWithoutNotify(false);
                diffDesc.text = euclidDesc.GetLocalizedString();
                break;
            case 2:
                modeToggles[0].SetIsOnWithoutNotify(false);
                modeToggles[1].SetIsOnWithoutNotify(false);
                diffDesc.text = keterDesc.GetLocalizedString();
                break;
        }

        menuClick.Play();
    }

    public void OpenOptionsMenu() {
        RevivalRuntimeEngine.ToggleOptionsMenu(true);
    }

    public void OpenAchievementsMenu() {
        RevivalRuntimeEngine.ToggleAchievementsMenu(true);
    }

    public void OpenCreditsMenu(bool open) {
        if (open) RPCHandler.SetDiscordRPC("Watching the Credits");
        else RPCHandler.SetDiscordRPC("In the Main Menu");
    }

    public void OpenLink(string link) {
        Application.OpenURL(link);
    }

    public void QuitGame() {
        Application.Quit();
    }

    #endregion
}