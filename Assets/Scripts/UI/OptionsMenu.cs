using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

/// <summary>
/// PURPOSE: Handles all things getting, applying, and saving settings. 
/// Heavily Canvas based (Lot's of references to UI Objects)
/// </summary>
public class OptionsMenu : MonoBehaviour {
    // singleton fella
    public static OptionsMenu Instance { get; private set; }

    // homies for the RemoteSettingsLoader
    public static UnityEvent<int> OnMinorGraphicsChanged = new UnityEvent<int>();
    public static UnityEvent<int> OnMajorGraphicsChanged = new UnityEvent<int>();
    public static UnityEvent<float> OnBrightnessChanged = new UnityEvent<float>();
    public static UnityEvent<bool> OnFogChanged = new UnityEvent<bool>();
    public static UnityEvent<bool> OnBloomChanged = new UnityEvent<bool>();
    public static UnityEvent<bool> OnSSRChanged = new UnityEvent<bool>();
    public static UnityEvent<bool> OnSSAOChanged = new UnityEvent<bool>();

    [Header("Graphics Settings")]
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private TMP_Dropdown windowModeDropdown;
    [SerializeField] private Toggle vSyncToggle;
    [SerializeField] private Toggle fpsCounterToggle;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private TMP_Dropdown antiAliasingDropdown;
    [SerializeField] private TMP_Dropdown shadowQualityDropdown;
    [SerializeField] private Slider brightnessSlider;
    [SerializeField] private TextMeshProUGUI brightnessText;
    [SerializeField] private Toggle fogToggle;
    [SerializeField] private Toggle bloomToggle;
    [SerializeField] private Toggle ssrToggle;
    [SerializeField] private Toggle ssaoToggle;

    [Header("Audio Settings")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private Slider voiceVolumeSlider;

    [Header("Gameplay Settings")]
    [SerializeField] private Slider lookSensSlider;
    [SerializeField] private TextMeshProUGUI lookSensText;
    [SerializeField] private Slider lookSmoothSlider;
    [SerializeField] private TextMeshProUGUI lookSmoothText;
    [SerializeField] private TMP_Dropdown langDropdown;

    [Header("Advanced Settings")]
    [SerializeField] private Toggle consoleToggle;

    [Header("References")]
    [SerializeField] private GameObject fpsDisplayObj;

    private SettingsData localSettings;

    private Vector2Int[] resolutions;
    private FullScreenMode[] windowModes;

    #region Unity Lifecycle

    private void Awake() {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start() {
        localSettings = RevivalRuntimeEngine.SettingsData;

        // TEMPORARY: Just to make sure nobody has their FPS stuck at low, manually put it to 9999
        // Will remove this when a new target FPS implementation is ready, maybe along with resolution scaling

        // Also resets the texture mipmap limit in case anyone had lowered the value before setting removal
        if (Application.targetFrameRate != 9999) Application.targetFrameRate = 9999;
        if (QualitySettings.globalTextureMipmapLimit != 0) QualitySettings.globalTextureMipmapLimit = 0;

        PopulateResolutions();
        PopulateWindowModes();
        PopulateAndInitLangDropdown();
        InitializeSettingsUI();
    }

    #endregion

    #region Private Methods

    // Fill out all the different settings with what's stored on the players machine
    // Or should I say YOUR MACHINE. Yeah, I know you're reading this...
    // Also automatically applies the settings because they applications are linked to the OnValueChanged stuff
    private void InitializeSettingsUI() {
        int winIndex = Mathf.Clamp(localSettings.windowMode, 0, windowModes.Length - 1);

        // resolutions is sorted largest to smallest, same order as the dropdown, so indices map 1:1
        int resIndex = 0;
        for (int i = 0; i < resolutions.Length; i++) {
            if (resolutions[i].x == localSettings.resolutionWidth && resolutions[i].y == localSettings.resolutionHeight) {
                resIndex = i;
                break;
            }
        }

        // Graphics and VFX settings
        resolutionDropdown.SetValueWithoutNotify(resIndex);
        windowModeDropdown.SetValueWithoutNotify(winIndex);
        vSyncToggle.SetIsOnWithoutNotify(localSettings.vSync);
        fpsCounterToggle.SetIsOnWithoutNotify(localSettings.fpsCounter);
        qualityDropdown.SetValueWithoutNotify(localSettings.qualityLevel);
        antiAliasingDropdown.SetValueWithoutNotify(localSettings.antiAliasingMode);
        shadowQualityDropdown.SetValueWithoutNotify(localSettings.shadowQualityMode);
        brightnessSlider.SetValueWithoutNotify((localSettings.brightness * 25f) + 50f);
        fogToggle.SetIsOnWithoutNotify(localSettings.enableFog);
        bloomToggle.SetIsOnWithoutNotify(localSettings.enableBloom);
        ssrToggle.SetIsOnWithoutNotify(localSettings.enableSSR);
        ssaoToggle.SetIsOnWithoutNotify(localSettings.enableSSAO);

        // Audio settings
        masterVolumeSlider.SetValueWithoutNotify(localSettings.masterVolume);
        musicVolumeSlider.SetValueWithoutNotify(localSettings.musicVolume);
        sfxVolumeSlider.SetValueWithoutNotify(localSettings.sfxVolume);
        voiceVolumeSlider.SetValueWithoutNotify(localSettings.voiceVolume);

        // Gameplay Settings
        lookSensSlider.SetValueWithoutNotify(localSettings.mouseSensitivity);
        lookSmoothSlider.SetValueWithoutNotify(localSettings.mouseSmoothing);

        // Refresh most sliders (Audio settings don't have displayed values atm)
        RefreshSliderTexts();

        // Advanced settings
        consoleToggle.SetIsOnWithoutNotify(localSettings.consoleEnabled);

        //frameLimitOption.SetActive(!localSettings.vSync);
        fpsDisplayObj.SetActive(localSettings.fpsCounter);
        QualitySettings.vSyncCount = localSettings.vSync ? 1 : 0;
    }

    // PURPOSE: Cool thing that automatically fills the res dropdown based what your monitor supports
    private void PopulateResolutions() {
        HashSet<Vector2Int> seen = new HashSet<Vector2Int>();
        List<Vector2Int> uniqueResolutions = new List<Vector2Int>();

        // Grab available screen resolutions and add them to uniqueResolutions
        // Avoids resolutions that have already been added (IE. the old 1920x1080@180hz resolutions)
        foreach (Resolution r in Screen.resolutions) {
            Vector2Int res = new Vector2Int(r.width, r.height);

            if (seen.Add(res)) {
                uniqueResolutions.Add(res);
            }
        }

        // Sort largest to smallest so the array order matches the dropdown order exactly
        uniqueResolutions.Sort((a, b) => a.x != b.x ? b.x.CompareTo(a.x) : b.y.CompareTo(a.y));
        resolutions = uniqueResolutions.ToArray();

        // Create a string list containing each resolution and display as something like (1920 [x] x 1080 [y])
        List<string> options = new List<string>(resolutions.Length);
        foreach (Vector2Int r in resolutions) {
            options.Add($"{r.x} x {r.y}");
        }

        // Clear existing options before adding the new ones from options just to be safe
        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(options);
    }

    private void PopulateWindowModes() {
        windowModes = new[] {
            FullScreenMode.ExclusiveFullScreen,
            FullScreenMode.FullScreenWindow,
            FullScreenMode.Windowed
        };

        List<string> options = new List<string>(windowModes.Length);
        foreach (FullScreenMode m in windowModes) {
            options.Add(m switch {
                FullScreenMode.ExclusiveFullScreen => "Fullscreen",
                FullScreenMode.FullScreenWindow => "Borderless",
                FullScreenMode.Windowed => "Windowed",
                _ => m.ToString()
            });
        }

        windowModeDropdown.ClearOptions();
        windowModeDropdown.AddOptions(options);
    }

    // haha init like british hahaahah im gonna get stabbed
    private void PopulateAndInitLangDropdown() {
        // Once we're all good with init on the localization settings set up the dropdown
        LocalizationSettings.InitializationOperation.Completed += _ => SetUpLangDropdown();
    }

    // PURPOSE: Gee I wonder what this does other than be a fat piece of work
    private void SetUpLangDropdown() {
        if (this == null) return;

        // Get available locales and if there are none then give up
        List<Locale> locales = LocalizationSettings.AvailableLocales.Locales;
        int count = locales.Count;
        if (count == 0) return;

        // Create an options list the size of the # of available locales and fill it with them
        List<TMP_Dropdown.OptionData> options = new List<TMP_Dropdown.OptionData>(count);
        for (int i = 0; i < count; i++) {
            options.Add(new TMP_Dropdown.OptionData(locales[i].LocaleName));
        }

        // Refresh and add the options
        langDropdown.ClearOptions();
        langDropdown.AddOptions(options);

        int index = localSettings.lang;
        bool needsDefault = index < 0 || index >= count;
        if (needsDefault) index = GetDefaultLocaleIndex(locales);

        langDropdown.SetValueWithoutNotify(index);
        langDropdown.RefreshShownValue();
        LocalizationSettings.SelectedLocale = locales[index];
        langDropdown.onValueChanged.AddListener(i => LocalizationSettings.SelectedLocale = locales[i]);

        if (needsDefault) {
            localSettings.lang = index;
            RevivalRuntimeEngine.SaveSettingsData();
        }
    }

    // PURPOSE: What do you think
    private void RefreshSliderTexts() {
        brightnessText.text = brightnessSlider.value.ToString();
        lookSensText.text = lookSensSlider.value.ToString();
        lookSmoothText.text = lookSmoothSlider.value.ToString();
    }

    // PURPOSE: Get your computers language so that can be used as the default
    // and if it can't get that for whatever reason use english instead
    private static int GetDefaultLocaleIndex(List<Locale> locales) {
        LocaleIdentifier system = Application.systemLanguage;

        int index = GetLocaleFromCode(locales, system.Code);
        if (index < 0) index = GetLocaleFromCode(locales, "en");
        return index < 0 ? 0 : index;
    }

    // PURPOSE: Attempt to retrieve a language from locales based on a string
    // Also I just fucking hate this
    private static int GetLocaleFromCode(List<Locale> locales, string code) {
        if (string.IsNullOrEmpty(code)) return -1;

        int langMatch = -1;
        int langLength = GetLangLength(code);

        for (int i = 0; i < locales.Count; i++) {
            string other = locales[i].Identifier.Code;

            // If an exact match for the locale that is being looked for is found then return that
            if (string.Equals(other, code, System.StringComparison.OrdinalIgnoreCase)) return i;

            // Otherwise remember the first language match and return that one instead
            if (langMatch < 0 && GetLangLength(other) == langLength
                && string.Compare(other, 0, code, 0, langLength, System.StringComparison.OrdinalIgnoreCase) == 0) {
                langMatch = i;
            }
        }

        return langMatch;
    }

    // PURPOSE: Get's the total length of a language without the hyphon in it
    private static int GetLangLength(string code) {
        int hyphon = code.IndexOf('-');
        return hyphon < 0 ? code.Length : hyphon;
    }

    #endregion

    #region Public Methods

    public void ApplyMinorGraphicsSettings() {
        // Set the vSync value and display framelimit if necessary
        localSettings.vSync = vSyncToggle.isOn;
        QualitySettings.vSyncCount = localSettings.vSync ? 1 : 0;

        // Set the fps counter value and display the fps counter if necessary
        localSettings.fpsCounter = fpsCounterToggle.isOn;
        fpsDisplayObj.SetActive(localSettings.fpsCounter);

        // Set Anti Aliasing value and broadcast to Remote Settings Loaders
        localSettings.antiAliasingMode = antiAliasingDropdown.value;

        // Broadcast OnMinorGraphicsChanged to Remote Settings Loaders and save changes to the settings file
        OnMinorGraphicsChanged.Invoke(localSettings.antiAliasingMode);
        RevivalRuntimeEngine.SaveSettingsData();
    }

    public void ApplyMajorGraphicsSettings() {
        localSettings.shadowQualityMode = shadowQualityDropdown.value;

        // Broadcast OnMajorGraphicsChanged to Remote Settings Loaders and save changes to the settings file
        OnMajorGraphicsChanged.Invoke(localSettings.shadowQualityMode);
        RevivalRuntimeEngine.SaveSettingsData();
    }

    public void ApplyBrightness() {
        RefreshSliderTexts();

        localSettings.brightness = (brightnessSlider.value - 50f) / 25f;
        OnBrightnessChanged.Invoke(localSettings.brightness);

        RevivalRuntimeEngine.SaveSettingsData();
    }

    // NOTE: Specifically for things NOT slider related to prevent constant updates!
    // Tis why the brightness setting is it's own ApplyBrightness() method
    public void ApplyVFXSettings() {
        localSettings.enableFog = fogToggle.isOn;
        localSettings.enableBloom = bloomToggle.isOn;
        localSettings.enableSSR = ssrToggle.isOn;
        localSettings.enableSSAO = ssaoToggle.isOn;

        OnFogChanged.Invoke(localSettings.enableFog);
        OnBloomChanged.Invoke(localSettings.enableBloom);
        OnSSRChanged.Invoke(localSettings.enableSSR);
        OnSSAOChanged.Invoke(localSettings.enableSSAO);

        RevivalRuntimeEngine.SaveSettingsData();
    }

    public void SetOverallQuality(int value) {
        QualitySettings.SetQualityLevel(value, true);
        RevivalRuntimeEngine.SaveSettingsData();
    }

    public void SetResolution(int index) {
        if ((uint)index >= resolutions.Length) return;
        Vector2Int r = resolutions[index];
        Screen.SetResolution(r.x, r.y, Screen.fullScreenMode);

        localSettings.resolutionWidth = r.x;
        localSettings.resolutionHeight = r.y;

        RevivalRuntimeEngine.SaveSettingsData();
    }

    public void SetWindowMode(int index) {
        if ((uint)index >= windowModes.Length) return;
        Screen.fullScreenMode = windowModes[index];
        localSettings.windowMode = index;

        RevivalRuntimeEngine.SaveSettingsData();
    }

    public void ApplyAudioSliders() {
        // Set all the volume values in the cached settings data to the slider values
        localSettings.masterVolume = masterVolumeSlider.value;
        localSettings.musicVolume = musicVolumeSlider.value;
        localSettings.sfxVolume = sfxVolumeSlider.value;
        localSettings.voiceVolume = voiceVolumeSlider.value;

        // Set all the volume values in the AudioManager to the slider values and apply them
        AudioManager.Instance.masterVolume = masterVolumeSlider.value;
        AudioManager.Instance.musicVolume = musicVolumeSlider.value;
        AudioManager.Instance.sfxVolume = sfxVolumeSlider.value;
        AudioManager.Instance.voiceVolume = voiceVolumeSlider.value;
        AudioManager.Instance.ApplyAllVolumes();

        RevivalRuntimeEngine.SaveSettingsData();
    }

    public void ApplyInputSliders() {
        RefreshSliderTexts();

        localSettings.mouseSensitivity = lookSensSlider.value;
        localSettings.mouseSmoothing = lookSmoothSlider.value;

        RevivalRuntimeEngine.SaveSettingsData();
    }

    public void ApplyGeneralSettings() {
        localSettings.lang = langDropdown.value;
        RevivalRuntimeEngine.SaveSettingsData();
    }

    public void ApplyAdvancedSettings() {
        localSettings.consoleEnabled = consoleToggle.isOn;
        RevivalRuntimeEngine.SaveSettingsData();
    }

    #endregion
}