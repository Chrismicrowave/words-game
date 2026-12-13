#if UNITY_EDITOR
using PlayerPrefs = FellowshipEditorPrefs;
#endif
using System;
using UnityEngine;
using UnityEngine.Audio;

public class SettingsManager : SingletonBehaviour<SettingsManager>
{

    [SerializeField] private AudioMixer mainMixer;

    // Must match DisplaySettingsController.Resolutions order
    private static readonly (int w, int h)[] Resolutions =
    {
        (1280, 720),
        (1920, 1080),
        (2560, 1440),
    };

    public const string KeyMasterVolume  = "settings_masterVolume";
    public const string KeySFXVolume     = "settings_sfxVolume";
    public const string KeyBGMVolume     = "settings_bgmVolume";
    public const string KeyFullscreen    = "settings_fullscreen";
    public const string KeyResolution    = "settings_resolution";
    public const string KeyActionPrompts = "settings_actionPrompts";
    public const string KeyCRTFilter     = "settings_crtFilter";
    public const string KeyScreenShake   = "settings_screenShake";

    // Panel visibility keys (used by UIController + BuildDefaultsApplier)
    public const string KeyWordsPanelOn = "WordsPanelOn";
    public const string KeyTimerPanelOn = "TimerPanelOn";
    public const string KeyInfoPanelOn  = "InfoPanelOn";
    public const string KeyActiveTab    = "ActiveTab";
    public const string KeyLevelPanelLastTab = "LevelPanel_LastTab";

    // Chinese language support
    public const string KeyShowPinyin   = "ShowPinyin";
    public const string KeyUILanguage   = "settings_uiLanguage";

    // Player identity
    public const string KeyPlayerName   = "PlayerName";

    public float MasterVolume
    {
        get => PlayerPrefs.GetFloat(KeyMasterVolume, 0.7f);
        set { PlayerPrefs.SetFloat(KeyMasterVolume, value); ApplyAudio(); }
    }

    public float SFXVolume
    {
        get => PlayerPrefs.GetFloat(KeySFXVolume, 0.7f);
        set { PlayerPrefs.SetFloat(KeySFXVolume, value); ApplyAudio(); }
    }

    public float BGMVolume
    {
        get => PlayerPrefs.GetFloat(KeyBGMVolume, 0.7f);
        set { PlayerPrefs.SetFloat(KeyBGMVolume, value); ApplyAudio(); }
    }

    public bool Fullscreen
    {
        get => PlayerPrefs.GetInt(KeyFullscreen, 0) == 1;
        set { PlayerPrefs.SetInt(KeyFullscreen, value ? 1 : 0); ApplyDisplay(); }
    }

    public int ResolutionIndex
    {
        get => PlayerPrefs.GetInt(KeyResolution, 1);
        set { PlayerPrefs.SetInt(KeyResolution, value); ApplyDisplay(); }
    }

    public bool ShowActionPrompts
    {
        get => PlayerPrefs.GetInt(KeyActionPrompts, 1) == 1;
        set => PlayerPrefs.SetInt(KeyActionPrompts, value ? 1 : 0);
    }

    public bool CRTFilter
    {
        get => PlayerPrefs.GetInt(KeyCRTFilter, 1) == 1;
        set { PlayerPrefs.SetInt(KeyCRTFilter, value ? 1 : 0); ApplyCRT(); }
    }

    public bool ScreenShake
    {
        get => PlayerPrefs.GetInt(KeyScreenShake, 1) == 1;
        set => PlayerPrefs.SetInt(KeyScreenShake, value ? 1 : 0);
    }

    public bool ShowPinyin
    {
        get => PlayerPrefs.GetInt(KeyShowPinyin, 1) == 1;
        set => PlayerPrefs.SetInt(KeyShowPinyin, value ? 1 : 0);
    }

    public string UILanguageCode
    {
        get => PlayerPrefs.GetString(KeyUILanguage, "en");
        set
        {
            PlayerPrefs.SetString(KeyUILanguage, value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Player display name used for leaderboards. Default: "Unnamed User #1234".</summary>
    public const string DefaultPlayerName = "Unnamed User #1234";
    public string PlayerName
    {
        get => PlayerPrefs.GetString(KeyPlayerName, DefaultPlayerName);
        set
        {
            string cleaned = value?.Trim() ?? DefaultPlayerName;
            if (string.IsNullOrEmpty(cleaned))
                cleaned = DefaultPlayerName;
            if (cleaned.Length > 16)
                cleaned = cleaned.Substring(0, 16);
            PlayerPrefs.SetString(KeyPlayerName, cleaned);
            PlayerPrefs.Save();
        }
    }

    public event Action OnSettingsChanged;

    protected override void Awake()
    {
        base.Awake();

        Load();
    }

    public void Load()
    {
        ApplyAudio();
        ApplyDisplay();
        ApplyCRT();
    }

    public void Save()
    {
        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }

    public void ResetToDefaults()
    {
        DeleteSettingsPreferenceKeys(PlayerPrefs.DeleteKey);

        BuildDefaultsApplier defaultsApplier = FindAnyObjectByType<BuildDefaultsApplier>();
        if (defaultsApplier != null)
            defaultsApplier.ApplyMissingDefaults();
        else
            PlayerPrefs.Save();

        Load();
        AppearanceSettings.NotifyChanged();
        OnSettingsChanged?.Invoke();
    }

    internal static void DeleteSettingsPreferenceKeys(Action<string> deleteKey)
    {
        if (deleteKey == null) throw new ArgumentNullException(nameof(deleteKey));

        deleteKey(KeyMasterVolume);
        deleteKey(KeySFXVolume);
        deleteKey(KeyBGMVolume);
        deleteKey(KeyFullscreen);
        deleteKey(KeyResolution);
        deleteKey(KeyActionPrompts);
        deleteKey(KeyCRTFilter);
        deleteKey(AppearanceSettings.InterfaceKey);
        deleteKey(AppearanceSettings.KeyboardKey);
        deleteKey(BackdropSettings.MotionKey);
        deleteKey(BackdropSettings.ColorKey);
        deleteKey(BackdropSettings.LargeKey);
        deleteKey(BackdropSettings.SmallKey);
        deleteKey(KeyScreenShake);
        deleteKey(KeyShowPinyin);
        deleteKey(KeyUILanguage);
        deleteKey(KeyWordsPanelOn);
        deleteKey(KeyTimerPanelOn);
        deleteKey(KeyInfoPanelOn);
        deleteKey(KeyActiveTab);
        deleteKey(KeyLevelPanelLastTab);
    }

    private void ApplyAudio()
    {
        if (mainMixer == null) return;
        mainMixer.SetFloat("MasterVolume", ToDb(MasterVolume));
        mainMixer.SetFloat("SFXVolume",    ToDb(SFXVolume));
        mainMixer.SetFloat("BGMVolume",    ToDb(BGMVolume));
    }

    private void ApplyDisplay()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // The size of the iframe is controlled by the host.
        return;
#else
        QualitySettings.vSyncCount = 0;
        int resIdx = Mathf.Clamp(ResolutionIndex, 0, Resolutions.Length - 1);
        var (w, h) = Resolutions[resIdx];

        FullScreenMode mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        Screen.SetResolution(w, h, mode);
#endif

    }
    
    private void ApplyCRT()
    {
        var filterManager = Services.Get<FilterManager>();
        if (filterManager != null)
            filterManager.SetFilter(0, CRTFilter);
    }

 

    private static float ToDb(float linear) =>
        linear > 0.001f ? Mathf.Log10(linear) * 20f : -80f;
}
