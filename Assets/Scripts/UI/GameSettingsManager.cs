
using UnityEngine;
using UnityEngine.Audio;

public class GameSettingsManager : MonoBehaviour
{
    public static GameSettingsManager Instance
    {
        get;
        private set;
    }

    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer;

    private const string MasterKey = "Settings_MasterVolume";
    private const string MusicKey = "Settings_MusicVolume";
    private const string EffectsKey = "Settings_EffectsVolume";

    private const string FullscreenKey = "Settings_Fullscreen";
    private const string WidthKey = "Settings_ResolutionWidth";
    private const string HeightKey = "Settings_ResolutionHeight";

    public int MasterVolume { get; private set; }
    public int MusicVolume { get; private set; }
    public int EffectsVolume { get; private set; }

    public bool Fullscreen { get; private set; }

    public int ResolutionWidth { get; private set; }
    public int ResolutionHeight { get; private set; }

    private bool audioInitialized;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        LoadSettings();
    }

    private void Start()
    {
        audioInitialized = true;

        ApplyAudioSettings();

        // Preserve the initial Player Settings
        // on the first launch.
        if (PlayerPrefs.HasKey(FullscreenKey) ||
            PlayerPrefs.HasKey(WidthKey) ||
            PlayerPrefs.HasKey(HeightKey))
        {
            ApplyDisplaySettings();
        }
    }

    private void LoadSettings()
    {
        MasterVolume = Mathf.Clamp(
            PlayerPrefs.GetInt(MasterKey, 100),
            0, 100
        );

        MusicVolume = Mathf.Clamp(
            PlayerPrefs.GetInt(MusicKey, 100),
            0, 100
        );

        EffectsVolume = Mathf.Clamp(
            PlayerPrefs.GetInt(EffectsKey, 100),
            0, 100
        );

        Fullscreen = PlayerPrefs.GetInt(
            FullscreenKey,
            Screen.fullScreen ? 1 : 0
        ) == 1;

        ResolutionWidth = Mathf.Max(
            1,
            PlayerPrefs.GetInt(
                WidthKey,
                Screen.width
            )
        );

        ResolutionHeight = Mathf.Max(
            1,
            PlayerPrefs.GetInt(
                HeightKey,
                Screen.height
            )
        );
    }

    public void SetMasterVolume(float value)
    {
        MasterVolume = Mathf.Clamp(
            Mathf.RoundToInt(value),
            0, 100
        );

        SetMixerVolume(
            "MasterVolume",
            MasterVolume
        );

        PlayerPrefs.SetInt(MasterKey, MasterVolume);
    }

    public void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp(
            Mathf.RoundToInt(value),
            0, 100
        );

        SetMixerVolume(
            "MusicVolume",
            MusicVolume
        );

        PlayerPrefs.SetInt(MusicKey, MusicVolume);
    }

    public void SetEffectsVolume(float value)
    {
        EffectsVolume = Mathf.Clamp(
            Mathf.RoundToInt(value),
            0, 100
        );

        SetMixerVolume(
            "EffectsVolume",
            EffectsVolume
        );

        PlayerPrefs.SetInt(EffectsKey, EffectsVolume);
    }

    private void SetMixerVolume(
        string parameter,
        int volume)
    {
        if (audioMixer == null || !audioInitialized)
            return;

        float normalizedVolume = volume / 100f;

        float decibels = normalizedVolume <= 0f
            ? -80f
            : Mathf.Max(
                -80f,
                20f * Mathf.Log10(normalizedVolume)
            );

        if (!audioMixer.SetFloat(parameter, decibels))
        {
            Debug.LogWarning(
                "Missing Audio Mixer parameter: " +
                parameter
            );
        }
    }

    private void ApplyAudioSettings()
    {
        SetMixerVolume(
            "MasterVolume",
            MasterVolume
        );

        SetMixerVolume(
            "MusicVolume",
            MusicVolume
        );

        SetMixerVolume(
            "EffectsVolume",
            EffectsVolume
        );
    }

    public void SetFullscreen(bool fullscreen)
    {
        Fullscreen = fullscreen;

        PlayerPrefs.SetInt(
            FullscreenKey,
            fullscreen ? 1 : 0
        );

        ApplyDisplaySettings();
        SaveSettings();
    }

    public void SetResolution(int width, int height)
    {
        ResolutionWidth = Mathf.Max(1, width);
        ResolutionHeight = Mathf.Max(1, height);

        PlayerPrefs.SetInt(
            WidthKey,
            ResolutionWidth
        );

        PlayerPrefs.SetInt(
            HeightKey,
            ResolutionHeight
        );

        ApplyDisplaySettings();
        SaveSettings();
    }

    private void ApplyDisplaySettings()
    {
        FullScreenMode mode = Fullscreen
            ? FullScreenMode.FullScreenWindow
            : FullScreenMode.Windowed;

        Screen.SetResolution(
            ResolutionWidth,
            ResolutionHeight,
            mode
        );
    }

    public void SaveSettings()
    {
        PlayerPrefs.Save();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && Instance == this)
            SaveSettings();
    }

    private void OnApplicationQuit()
    {
        if (Instance == this)
            SaveSettings();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SaveSettings();
            Instance = null;
        }
    }
}
