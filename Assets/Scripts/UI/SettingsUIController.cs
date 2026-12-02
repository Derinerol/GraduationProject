
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsUIController : MonoBehaviour
{
    [Header("Audio Sliders")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider effectsSlider;

    [Header("Audio Value Text")]
    [SerializeField] private TMP_Text masterValueText;
    [SerializeField] private TMP_Text musicValueText;
    [SerializeField] private TMP_Text effectsValueText;

    [Header("Display Settings")]
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private TMP_Dropdown resolutionDropdown;

    private readonly List<Vector2Int> resolutions =
        new List<Vector2Int>();

    private GameSettingsManager settings;

    private bool initialized;

    private void Awake()
    {
        masterSlider.onValueChanged.AddListener(
            OnMasterVolumeChanged
        );

        musicSlider.onValueChanged.AddListener(
            OnMusicVolumeChanged
        );

        effectsSlider.onValueChanged.AddListener(
            OnEffectsVolumeChanged
        );

        fullscreenToggle.onValueChanged.AddListener(
            OnFullscreenChanged
        );

        resolutionDropdown.onValueChanged.AddListener(
            OnResolutionChanged
        );
    }

    private void Start()
    {
        initialized = true;
        RefreshUI();
    }

    private void OnEnable()
    {
        if (initialized)
            RefreshUI();
    }

    private void RefreshUI()
    {
        settings = GameSettingsManager.Instance;

        if (settings == null)
        {
            Debug.LogError(
                "SettingsUIController: " +
                "GameSettingsManager not found."
            );

            return;
        }

        masterSlider.SetValueWithoutNotify(
            settings.MasterVolume
        );

        musicSlider.SetValueWithoutNotify(
            settings.MusicVolume
        );

        effectsSlider.SetValueWithoutNotify(
            settings.EffectsVolume
        );

        masterValueText.text =
            settings.MasterVolume.ToString();

        musicValueText.text =
            settings.MusicVolume.ToString();

        effectsValueText.text =
            settings.EffectsVolume.ToString();

        fullscreenToggle.SetIsOnWithoutNotify(
            settings.Fullscreen
        );

        PopulateResolutions();
    }

    private void PopulateResolutions()
    {
        resolutions.Clear();

        foreach (Resolution resolution in Screen.resolutions)
        {
            Vector2Int size = new Vector2Int(
                resolution.width,
                resolution.height
            );

            if (!resolutions.Contains(size))
                resolutions.Add(size);
        }

        Vector2Int savedResolution = new Vector2Int(
            settings.ResolutionWidth,
            settings.ResolutionHeight
        );

        if (!resolutions.Contains(savedResolution))
            resolutions.Add(savedResolution);

        resolutions.Sort((a, b) =>
        {
            int widthComparison =
                b.x.CompareTo(a.x);

            return widthComparison != 0
                ? widthComparison
                : b.y.CompareTo(a.y);
        });

        List<string> options = new List<string>();

        foreach (Vector2Int resolution in resolutions)
        {
            options.Add(
                resolution.x + " × " + resolution.y
            );
        }

        resolutionDropdown.ClearOptions();

        resolutionDropdown.AddOptions(options);

        int selectedIndex =
            resolutions.IndexOf(savedResolution);

        resolutionDropdown.SetValueWithoutNotify(
            Mathf.Max(0, selectedIndex)
        );

        resolutionDropdown.RefreshShownValue();
    }

    private void OnMasterVolumeChanged(float value)
    {
        if (settings == null)
            return;

        settings.SetMasterVolume(value);

        masterValueText.text =
            settings.MasterVolume.ToString();
    }

    private void OnMusicVolumeChanged(float value)
    {
        if (settings == null)
            return;

        settings.SetMusicVolume(value);

        musicValueText.text =
            settings.MusicVolume.ToString();
    }

    private void OnEffectsVolumeChanged(float value)
    {
        if (settings == null)
            return;

        settings.SetEffectsVolume(value);

        effectsValueText.text =
            settings.EffectsVolume.ToString();
    }

    private void OnFullscreenChanged(bool fullscreen)
    {
        if (settings == null)
            return;

        settings.SetFullscreen(fullscreen);
    }

    private void OnResolutionChanged(int index)
    {
        if (settings == null)
            return;

        if (index < 0 || index >= resolutions.Count)
            return;

        Vector2Int resolution = resolutions[index];

        settings.SetResolution(
            resolution.x,
            resolution.y
        );
    }

    private void OnDisable()
    {
        if (settings != null)
            settings.SaveSettings();
    }

    private void OnDestroy()
    {
        masterSlider.onValueChanged.RemoveListener(
            OnMasterVolumeChanged
        );

        musicSlider.onValueChanged.RemoveListener(
            OnMusicVolumeChanged
        );

        effectsSlider.onValueChanged.RemoveListener(
            OnEffectsVolumeChanged
        );

        fullscreenToggle.onValueChanged.RemoveListener(
            OnFullscreenChanged
        );

        resolutionDropdown.onValueChanged.RemoveListener(
            OnResolutionChanged
        );
    }
}
