#if UNITY_EDITOR
using PlayerPrefs = FellowshipEditorPrefs;
#endif
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DisplaySettingsController : MonoBehaviour
{
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Toggle crtToggle;
    [SerializeField] private TextMeshProUGUI resolutionLabel;
    [SerializeField] private Toggle screenshakeToggle;
    [SerializeField] private Toggle showPinyinToggle;   // optional — hidden if null
    [SerializeField] private ChineseDisplayController chineseDisplay; // optional
    [SerializeField] private Dropdown languageDropdown;

    private static readonly (int w, int h)[] Resolutions =
    {
        (1280, 720),
        (1920, 1080),
        (2560, 1440),
    };

    private int _resIndex;
    private bool _initializing;

    void OnEnable()
    {
        BindToggleListeners();
        RefreshFromSettings();
    }

    private void BindToggleListeners()
    {
        if (fullscreenToggle != null)
        {
            fullscreenToggle.onValueChanged.RemoveListener(OnFullscreenChanged);
            fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
        }
        if (crtToggle != null)
        {
            crtToggle.onValueChanged.RemoveListener(OnCRTChanged);
            crtToggle.onValueChanged.AddListener(OnCRTChanged);
        }
        if (screenshakeToggle != null)
        {
            screenshakeToggle.onValueChanged.RemoveListener(OnScreenShakeChanged);
            screenshakeToggle.onValueChanged.AddListener(OnScreenShakeChanged);
        }

        if (showPinyinToggle != null)
        {
            showPinyinToggle.onValueChanged.RemoveListener(OnShowPinyinChanged);
            showPinyinToggle.onValueChanged.AddListener(OnShowPinyinChanged);
        }

        if (languageDropdown != null)
        {
            languageDropdown.onValueChanged.RemoveListener(OnLanguageChanged);
            languageDropdown.onValueChanged.AddListener(OnLanguageChanged);
        }
    }

    public void RefreshFromSettings()
    {
        _initializing = true;

        SettingsManager settings = Services.Get<SettingsManager>();
        bool fs = settings != null
            ? settings.Fullscreen
            : PlayerPrefs.GetInt(SettingsManager.KeyFullscreen, 0) == 1;
        bool crt = settings != null
            ? settings.CRTFilter
            : PlayerPrefs.GetInt(SettingsManager.KeyCRTFilter, 1) == 1;
        bool ss = settings != null
            ? settings.ScreenShake
            : PlayerPrefs.GetInt(SettingsManager.KeyScreenShake, 1) == 1;
        bool pinyin = settings != null
            ? settings.ShowPinyin
            : PlayerPrefs.GetInt(SettingsManager.KeyShowPinyin, 1) == 1;

        _resIndex = settings != null
            ? settings.ResolutionIndex
            : PlayerPrefs.GetInt(SettingsManager.KeyResolution, 1);

        fullscreenToggle?.SetIsOnWithoutNotify(fs);
        crtToggle?.SetIsOnWithoutNotify(crt);
        screenshakeToggle?.SetIsOnWithoutNotify(ss);
        showPinyinToggle?.SetIsOnWithoutNotify(pinyin);

        string currentCode = settings != null
            ? settings.UILanguageCode
            : PlayerPrefs.GetString(SettingsManager.KeyUILanguage, "en");
        languageDropdown?.SetValueWithoutNotify(currentCode == "zh-Hans" ? 1 : 0);

        RefreshResolutionLabel();
        chineseDisplay?.SetPinyinVisible(pinyin);

        var locale = UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.GetLocale(currentCode);
        if (locale != null)
            UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale = locale;

        _initializing = false;
    }

    public void OnFullscreenChanged(bool value)
    {
        if (_initializing) return;

        if (Services.Get<SettingsManager>() != null) Services.Get<SettingsManager>().Fullscreen = value;
        else { PlayerPrefs.SetInt(SettingsManager.KeyFullscreen, value ? 1 : 0); Screen.fullScreen = value; }

        PlayerPrefs.Save();
    }

    public void OnCRTChanged(bool value)
    {
        if (_initializing) return;

        if (Services.Get<SettingsManager>() != null) Services.Get<SettingsManager>().CRTFilter = value;
        else PlayerPrefs.SetInt(SettingsManager.KeyCRTFilter, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void OnScreenShakeChanged(bool value)
    {
        if (_initializing) return;

        if (Services.Get<SettingsManager>() != null) Services.Get<SettingsManager>().ScreenShake = value;
        else PlayerPrefs.SetInt(SettingsManager.KeyScreenShake, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void OnShowPinyinChanged(bool value)
    {
        if (_initializing) return;

        if (Services.Get<SettingsManager>() != null) Services.Get<SettingsManager>().ShowPinyin = value;
        else PlayerPrefs.SetInt(SettingsManager.KeyShowPinyin, value ? 1 : 0);

        chineseDisplay?.SetPinyinVisible(value);
        PlayerPrefs.Save();
    }

    public void OnPrevResolution()
    {
        _resIndex = (_resIndex - 1 + Resolutions.Length) % Resolutions.Length;
        ApplyResolution();
    }

    public void OnNextResolution()
    {
        _resIndex = (_resIndex + 1) % Resolutions.Length;
        ApplyResolution();
    }

    private void ApplyResolution()
    {
        if (Services.Get<SettingsManager>() != null) Services.Get<SettingsManager>().ResolutionIndex = _resIndex;
        else PlayerPrefs.SetInt(SettingsManager.KeyResolution, _resIndex);
        var (w, h) = Resolutions[_resIndex];
        bool fs = Services.Get<SettingsManager>() != null ? Services.Get<SettingsManager>().Fullscreen : Screen.fullScreen;

        Screen.SetResolution(w, h, fs); 
        
        RefreshResolutionLabel();
        PlayerPrefs.Save();
    }

    private void RefreshResolutionLabel()
    {
        if (resolutionLabel == null) return;
        var (w, h) = Resolutions[Mathf.Clamp(_resIndex, 0, Resolutions.Length - 1)];
        resolutionLabel.text = $"{w} x {h}";
    }

    public void OnLanguageChanged(int index)
    {
        string code = index == 1 ? "zh-Hans" : "en";
        if (Services.Get<SettingsManager>() != null)
            Services.Get<SettingsManager>().UILanguageCode = code;
        else
            PlayerPrefs.SetString(SettingsManager.KeyUILanguage, code);

        var locale = UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.GetLocale(code);
        if (locale != null)
            UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale = locale;
    }
}
