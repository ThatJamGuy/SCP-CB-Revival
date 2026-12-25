[System.Serializable]
public class SettingsData {
    // Default values for the settings JSON file

    // Graphics
    public int resolutionWidth = 1920;
    public int resolutionHeight = 1080;
    public int windowMode;
    public bool fpsCounter = false;
    public int qualityLevel;
    public int antiAliasingMode; // 0 - None, 1 - FXAA, 2 - TAA, 3 - SMAA
    public int shadowQualityMode; // 0 - High, 1 - Medium, 2 - Low, 3 - None
    public bool vSync = true;
    public float brightness = 0; // 0 (50 on slider) - Default factory brightness (What I see when making the game)
    public bool enableFog = true;
    public bool enableBloom = true;
    public bool enableSSR = true;
    public bool enableSSAO = false;

    // Audio
    public float masterVolume = 1f;
    public float musicVolume = 1f;
    public float sfxVolume = 1f;
    public float voiceVolume = 1f;

    // General
    public float mouseSensitivity = 25f;
    public float mouseSmoothing = 85f;
    public int lang = -1; // Edit: nvmd it's in alphabetical order so I'm setting this to -1 now
    public int statueModel;

    // Advanced
    public bool consoleEnabled = false;
}