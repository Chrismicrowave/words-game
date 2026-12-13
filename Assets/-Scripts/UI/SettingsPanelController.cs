using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using Words.UiMockups.WordListHub;

public partial class SettingsPanelController : MonoBehaviour
{
    [SerializeField] private GameObject audioPanel;
    [SerializeField] private GameObject displayPanel;
    [SerializeField] private GameObject gameplayPanel;
    [SerializeField] private GameObject customPanel;

    [SerializeField] private Image audioTabBtn;
    [SerializeField] private Image displayTabBtn;
    [SerializeField] private Image gameplayTabBtn;
    [SerializeField] private Image customTabBtn;

    [SerializeField] private Color tabActiveColor   = new Color(1f, 0.5f, 0f, 1f);
    [SerializeField] private Color tabInactiveColor = Color.white;
    [SerializeField] private TMP_Text appearancePlaceholder;
    [SerializeField] private PaletteTargets paletteTargets = new PaletteTargets();
    private AppearancePicker appearancePicker;
    private Image activeTab;

    [Header("Username")]
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private Button usernameOkBtn;
    [SerializeField] private Button usernameBackBtn;
    [SerializeField] private Color usernameDefaultColor = Color.white;
    [SerializeField] private Color usernameEditColor = Color.black;

    [Header("Delete Player Data")]
    [SerializeField] private Button deletePlayerDataButton;
    [SerializeField] private CanvasGroup settingsCardCanvasGroup;
    [SerializeField] private GameObject deletePlayerDataConfirmationRoot;
    [SerializeField] private RectTransform deletePlayerDataDialogCard;
    [SerializeField] private CanvasGroup deletePlayerDataDialogCanvasGroup;
    [SerializeField] private Button deletePlayerDataConfirmButton;
    [SerializeField] private Button deletePlayerDataCancelButton;
    [SerializeField] private TMP_Text deletePlayerDataBodyText;
    [SerializeField] private TMP_Text deletePlayerDataStatusText;

    private TextMeshProUGUI usernameText;
    private string usernameBeforeEdit;
    private bool usernameEditing;
    private bool deletePlayerDataConfirmationOpen;
    private bool deletePlayerDataOperationStarted;
    private bool deletePlayerDataTransitioning;
    private bool deletePlayerDataPendingCommit;
    private Coroutine deletePlayerDataTransitionCoroutine;
#if UNITY_EDITOR
    [NonSerialized] private Func<GameResetResult> deletePlayerDataDeletionOverride;
#endif

    private const float DeletePlayerDataDialogTransitionDuration = 0.16f;

    private const string DeletePlayerDataUnavailableKey = "UI.Settings.DeletePlayerData.Unavailable";
    private const string DeletePlayerDataFailedKey = "UI.Settings.DeletePlayerData.Failed";
    private const string DeletePlayerDataRecoveryFailedKey = "UI.Settings.DeletePlayerData.RecoveryFailed";
    private const string DeletePlayerDataSuccessKey = "UI.Settings.DeletePlayerData.Success";
    private const string DeletePlayerDataProfileSkippedKey = "UI.Settings.DeletePlayerData.ProfileSkipped";

    void Awake()
    {
        if (usernameInput != null)
        {
            usernameInput.characterLimit = 16;
            usernameText = usernameInput.textComponent as TextMeshProUGUI;
            usernameInput.onSelect.AddListener(_ => EnterUsernameEdit());
            usernameInput.onDeselect.AddListener(_ => { /* ignore — OK/Back handle exit */ });
        }
        if (usernameOkBtn != null)
            usernameOkBtn.onClick.AddListener(OnUsernameOk);
        if (usernameBackBtn != null)
            usernameBackBtn.onClick.AddListener(OnUsernameBack);
        if (deletePlayerDataButton != null)
            deletePlayerDataButton.onClick.AddListener(OpenDeletePlayerDataConfirmation);
        if (deletePlayerDataConfirmButton != null)
            deletePlayerDataConfirmButton.onClick.AddListener(ConfirmDeletePlayerData);
        if (deletePlayerDataCancelButton != null)
            deletePlayerDataCancelButton.onClick.AddListener(CancelDeletePlayerDataConfirmation);
    }

    void OnEnable()
    {
        if (settingsLayout == null && Application.isPlaying && settingsCardCanvasGroup != null
            && audioPanel != null && displayPanel != null && gameplayPanel != null && customPanel != null)
            settingsLayout = new SettingsLayout(this);
        AppearanceSettings.Changed += RefreshAppearance;
        LocalizationSettings.SelectedLocaleChanged += RefreshLocale;
        if (settingsLayout != null)
            RefreshLocale(LocalizationSettings.SelectedLocale);
        RefreshAppearance();
        if (Services.Get<InputHandler>() != null) Services.Get<InputHandler>().SetGameplayBlocked(this, true);
        if (deletePlayerDataConfirmationRoot != null)
            deletePlayerDataConfirmationRoot.SetActive(false);
        deletePlayerDataConfirmationOpen = false;
        if (deletePlayerDataButton != null)
            deletePlayerDataButton.interactable = !deletePlayerDataOperationStarted;
        SetSettingsCardInteractable(true);
        ShowAudio(); // default to Audio tab
    }

    void OnDisable()
    {
        AppearanceSettings.Changed -= RefreshAppearance;
        LocalizationSettings.SelectedLocaleChanged -= RefreshLocale;
        if (deletePlayerDataTransitionCoroutine != null)
        {
            StopCoroutine(deletePlayerDataTransitionCoroutine);
            deletePlayerDataTransitionCoroutine = null;
        }
        bool commitConfirmedDeletion = deletePlayerDataPendingCommit;
        deletePlayerDataPendingCommit = false;
        deletePlayerDataTransitioning = false;
        deletePlayerDataConfirmationOpen = false;
        if (deletePlayerDataConfirmationRoot != null)
            deletePlayerDataConfirmationRoot.SetActive(false);
        if (deletePlayerDataDialogCanvasGroup != null)
        {
            deletePlayerDataDialogCanvasGroup.alpha = 1f;
            deletePlayerDataDialogCanvasGroup.interactable = true;
            deletePlayerDataDialogCanvasGroup.blocksRaycasts = true;
        }
        if (deletePlayerDataDialogCard != null)
            deletePlayerDataDialogCard.localScale = Vector3.one;
        SetSettingsCardInteractable(true);
        if (Services.Get<InputHandler>() != null)
            Services.Get<InputHandler>().SetGameplayBlocked(this, false);

        if (commitConfirmedDeletion)
        {
            deletePlayerDataOperationStarted = true;
            ExecutePlayerDataDeletion();
        }
    }

    void Update()
    {
        appearancePicker?.TickPreview();
        settingsLayout?.UpdateValues();
        Keyboard keyboard = Keyboard.current;
        HandleDeletePlayerDataCancelInput(keyboard != null && keyboard.escapeKey.wasPressedThisFrame);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    public void ShowAudio()
    {
        SetActive(audioPanel, gameplayPanel, displayPanel, customPanel);
        SetTabColors(audioTabBtn);
    }

    public void ShowDisplay()
    {
        SetActive(displayPanel, gameplayPanel, audioPanel, customPanel);
        SetTabColors(displayTabBtn);
    }

    public void ShowGameplay()
    {
        SetActive(gameplayPanel, audioPanel, displayPanel, customPanel);
        SetTabColors(gameplayTabBtn);
        RefreshUsername();
    }

    public void ShowCustom()
    {
        if (customPanel != null && appearancePicker == null && customTabBtn != null)
        {
            if (appearancePlaceholder != null) appearancePlaceholder.gameObject.SetActive(false);
            var label = customTabBtn.GetComponentInChildren<TMP_Text>(true);
            appearancePicker = new AppearancePicker(customPanel.transform, settingsLayout?.Font ?? (label != null ? label.font : TMP_Settings.defaultFontAsset));
        }
        SetActive(customPanel, gameplayPanel, audioPanel, displayPanel);
        SetTabColors(customTabBtn);
    }

    private void RefreshAppearance()
    {
        var palette = InterfacePalette.Current;
        paletteTargets?.Apply(palette);
        usernameDefaultColor = palette.Ink;
        usernameEditColor = palette.Accent;
        tabActiveColor = palette.Tab;
        tabInactiveColor = palette.Tile;
        if (activeTab != null) RefreshTabs(palette);
        settingsLayout?.Refresh(palette, activeTab);
        if (usernameText != null)
            usernameText.color = usernameEditing ? usernameEditColor : usernameDefaultColor;
        appearancePicker?.Refresh();
    }

    private void RefreshLocale(Locale locale)
    {
        settingsLayout?.Localize(locale);
        appearancePicker?.Refresh();
    }

    public void ResetToDefaults()
    {
        SettingsManager settings = Services.Get<SettingsManager>();
        if (settings == null) return;

        settings.ResetToDefaults();
        RefreshUsername();

        foreach (AudioSettingsController controller in GetComponentsInChildren<AudioSettingsController>(true))
            controller.RefreshFromSettings();
        foreach (DisplaySettingsController controller in GetComponentsInChildren<DisplaySettingsController>(true))
            controller.RefreshFromSettings();

        LevelPanelController levelPanel = FindAnyObjectByType<LevelPanelController>(FindObjectsInactive.Include);
        levelPanel?.ApplyResetTabPreference();
    }

    public void OpenDeletePlayerDataConfirmation()
    {
        if (deletePlayerDataOperationStarted
            || deletePlayerDataTransitioning
            || deletePlayerDataConfirmationRoot == null
            || deletePlayerDataConfirmButton == null
            || deletePlayerDataCancelButton == null)
            return;

        deletePlayerDataConfirmationOpen = true;
        deletePlayerDataConfirmButton.gameObject.SetActive(true);
        deletePlayerDataCancelButton.gameObject.SetActive(true);
        if (deletePlayerDataBodyText != null)
            deletePlayerDataBodyText.gameObject.SetActive(true);
        if (deletePlayerDataStatusText != null)
            deletePlayerDataStatusText.gameObject.SetActive(false);

        deletePlayerDataConfirmationRoot.SetActive(true);
        SetSettingsCardInteractable(false);
        SetDeletePlayerDataActionButtonsInteractable(false);
        SetDeletePlayerDataCanvasState(0f, 0.94f, false);
        SelectDeletePlayerDataCancelButton();
        StartDeletePlayerDataTransition(true, () =>
        {
            SetDeletePlayerDataActionButtonsInteractable(true);
            SelectDeletePlayerDataCancelButton();
        });
    }

    public void CancelDeletePlayerDataConfirmation()
    {
        if (!deletePlayerDataConfirmationOpen || deletePlayerDataOperationStarted || deletePlayerDataTransitioning)
            return;

        deletePlayerDataConfirmationOpen = false;
        SetDeletePlayerDataActionButtonsInteractable(false);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        StartDeletePlayerDataTransition(false, () =>
        {
            if (deletePlayerDataConfirmationRoot != null)
                deletePlayerDataConfirmationRoot.SetActive(false);
            SetSettingsCardInteractable(true);
        });
    }

    public void ConfirmDeletePlayerData()
    {
        if (!deletePlayerDataConfirmationOpen || deletePlayerDataOperationStarted || deletePlayerDataTransitioning)
            return;

        deletePlayerDataConfirmationOpen = false;
        deletePlayerDataOperationStarted = true;
        deletePlayerDataPendingCommit = true;
        SetDeletePlayerDataActionButtonsInteractable(false);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        SetSettingsCardInteractable(false);
        StartDeletePlayerDataTransition(false, CompleteConfirmedPlayerDataDeletion);
    }

    private void CompleteConfirmedPlayerDataDeletion()
    {
        deletePlayerDataPendingCommit = false;
        GameResetResult result = ExecutePlayerDataDeletion();
        if (result == null)
        {
            deletePlayerDataOperationStarted = false;
            deletePlayerDataConfirmationOpen = true;
            ShowDeletePlayerDataStatus(DeletePlayerDataUnavailableKey);
            SetDeletePlayerDataCanvasState(0f, 0.94f, false);
            SelectDeletePlayerDataCancelButton();
            StartDeletePlayerDataTransition(true, () =>
            {
                SetDeletePlayerDataActionButtonsInteractable(true);
                SelectDeletePlayerDataCancelButton();
            });
            return;
        }

        if (result.Succeeded)
        {
            HideDeletePlayerDataActionButtons();
            ShowDeletePlayerDataStatus(result.LocalAchievementProfileSkipped
                ? DeletePlayerDataProfileSkippedKey
                : DeletePlayerDataSuccessKey);
            SetDeletePlayerDataCanvasState(0f, 0.94f, false);
            StartDeletePlayerDataTransition(true);
            return;
        }

        ShowDeletePlayerDataStatus(result.RollbackSucceeded
            ? DeletePlayerDataFailedKey
            : DeletePlayerDataRecoveryFailedKey, result.Message);
        if (result.RollbackSucceeded)
        {
            deletePlayerDataOperationStarted = false;
            deletePlayerDataConfirmationOpen = true;
            SetDeletePlayerDataCanvasState(0f, 0.94f, false);
            SelectDeletePlayerDataCancelButton();
            StartDeletePlayerDataTransition(true, () =>
            {
                SetDeletePlayerDataActionButtonsInteractable(true);
                SelectDeletePlayerDataCancelButton();
            });
        }
        else
        {
            HideDeletePlayerDataActionButtons();
            SetDeletePlayerDataCanvasState(0f, 0.94f, false);
            StartDeletePlayerDataTransition(true);
        }
    }

    private GameResetResult ExecutePlayerDataDeletion()
    {
#if UNITY_EDITOR
        if (deletePlayerDataDeletionOverride != null)
            return deletePlayerDataDeletionOverride();
#endif

        GameCoordinator coordinator = Services.Get<GameCoordinator>();
        return coordinator != null ? coordinator.DeleteCurrentLocalPlayerData() : null;
    }

    private void HandleDeletePlayerDataCancelInput(bool cancelPressedThisFrame)
    {
        if (cancelPressedThisFrame && deletePlayerDataConfirmationOpen && !deletePlayerDataTransitioning)
            CancelDeletePlayerDataConfirmation();
    }

    private void SelectDeletePlayerDataCancelButton()
    {
        if (EventSystem.current != null && deletePlayerDataCancelButton != null)
            EventSystem.current.SetSelectedGameObject(deletePlayerDataCancelButton.gameObject);
    }

    private void HideDeletePlayerDataActionButtons()
    {
        if (deletePlayerDataConfirmButton != null)
            deletePlayerDataConfirmButton.gameObject.SetActive(false);
        if (deletePlayerDataCancelButton != null)
            deletePlayerDataCancelButton.gameObject.SetActive(false);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void SetSettingsCardInteractable(bool interactable)
    {
        if (settingsCardCanvasGroup == null)
            return;

        settingsCardCanvasGroup.interactable = interactable;
        settingsCardCanvasGroup.blocksRaycasts = interactable;
    }

    private void SetDeletePlayerDataActionButtonsInteractable(bool interactable)
    {
        if (deletePlayerDataConfirmButton != null)
            deletePlayerDataConfirmButton.interactable = interactable;
        if (deletePlayerDataCancelButton != null)
            deletePlayerDataCancelButton.interactable = interactable;
    }

    private void SetDeletePlayerDataCanvasState(float alpha, float scale, bool interactable)
    {
        if (deletePlayerDataDialogCanvasGroup != null)
        {
            deletePlayerDataDialogCanvasGroup.alpha = alpha;
            deletePlayerDataDialogCanvasGroup.interactable = interactable;
            deletePlayerDataDialogCanvasGroup.blocksRaycasts = true;
        }
        if (deletePlayerDataDialogCard != null)
            deletePlayerDataDialogCard.localScale = Vector3.one * scale;
    }

    private void StartDeletePlayerDataTransition(bool showing, Action completed = null)
    {
        if (deletePlayerDataTransitionCoroutine != null)
            StopCoroutine(deletePlayerDataTransitionCoroutine);

        if (!Application.isPlaying || DeletePlayerDataDialogTransitionDuration <= 0f)
        {
            SetDeletePlayerDataCanvasState(showing ? 1f : 0f, showing ? 1f : 0.94f, showing);
            deletePlayerDataTransitioning = false;
            completed?.Invoke();
            return;
        }

        deletePlayerDataTransitionCoroutine = StartCoroutine(AnimateDeletePlayerDataDialog(showing, completed));
    }

    private IEnumerator AnimateDeletePlayerDataDialog(bool showing, Action completed)
    {
        deletePlayerDataTransitioning = true;
        float duration = DeletePlayerDataDialogTransitionDuration;
        float fromAlpha = showing ? 0f : 1f;
        float toAlpha = showing ? 1f : 0f;
        float fromScale = showing ? 0.94f : 1f;
        float toScale = showing ? 1f : 0.94f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            SetDeletePlayerDataCanvasState(
                Mathf.Lerp(fromAlpha, toAlpha, t),
                Mathf.Lerp(fromScale, toScale, t),
                showing && t >= 1f);
            yield return null;
        }

        SetDeletePlayerDataCanvasState(toAlpha, toScale, showing);
        deletePlayerDataTransitionCoroutine = null;
        deletePlayerDataTransitioning = false;
        completed?.Invoke();
    }

    private void ShowDeletePlayerDataStatus(string key, string detail = null)
    {
        if (deletePlayerDataStatusText == null)
            return;

        if (deletePlayerDataBodyText != null)
            deletePlayerDataBodyText.gameObject.SetActive(false);
        string message = LocalizationService.Get("UI", key);
        if (!string.IsNullOrWhiteSpace(detail))
            message += "\n\n" + detail.Trim();
        deletePlayerDataStatusText.text = message;
        deletePlayerDataStatusText.gameObject.SetActive(true);
    }

    // ── Username editing ───────────────────────────────────────────────────────────

    private void RefreshUsername()
    {
        usernameEditing = false;
        if (usernameInput != null)
        {
            usernameInput.text = Services.Get<SettingsManager>()?.PlayerName ?? "Unnamed User #1234";
            usernameInput.interactable = true; // still clickable to start editing
            if (usernameText != null)
                usernameText.color = usernameDefaultColor;
        }
        if (usernameOkBtn != null) usernameOkBtn.gameObject.SetActive(settingsLayout != null);
        if (usernameBackBtn != null) usernameBackBtn.gameObject.SetActive(false);
    }

    private void EnterUsernameEdit()
    {
        if (usernameEditing) return;
        usernameEditing = true;
        usernameBeforeEdit = usernameInput?.text ?? "";

        if (usernameText != null)
            usernameText.color = usernameEditColor;
        if (usernameOkBtn != null) usernameOkBtn.gameObject.SetActive(true);
        if (usernameBackBtn != null) usernameBackBtn.gameObject.SetActive(true);
    }

    private void ExitUsernameEdit(bool save)
    {
        if (!usernameEditing) return;
        usernameEditing = false;

        if (save)
            SaveUsername();
        else if (usernameInput != null)
            usernameInput.text = usernameBeforeEdit; // revert

        // Return to default display
        if (usernameText != null)
            usernameText.color = usernameDefaultColor;
        if (usernameOkBtn != null) usernameOkBtn.gameObject.SetActive(settingsLayout != null);
        if (usernameBackBtn != null) usernameBackBtn.gameObject.SetActive(false);
    }

    private void SaveUsername()
    {
        if (Services.Get<SettingsManager>() == null) return;
        string name = usernameInput?.text?.Trim();
        if (string.IsNullOrEmpty(name))
            name = "Unnamed User #1234";
        if (name.Length > 16)
            name = name.Substring(0, 16);
        Services.Get<SettingsManager>().PlayerName = name;
    }

    private void OnUsernameOk()
    {
        ExitUsernameEdit(true);
    }

    private void OnUsernameBack()
    {
        ExitUsernameEdit(false);
    }

    // ── Helpers ─────────────────────────────────────────────────────────────────────

    private void SetActive(GameObject active, params GameObject[] inactive)
    {
        if (active != null) active.SetActive(true);
        settingsLayout?.Show(active);
        foreach (var go in inactive)
            if (go != null) go.SetActive(false);
    }

    private void SetTabColors(Image active)
    {
        activeTab = active;
        RefreshTabs(InterfacePalette.Current);
    }

    private void RefreshTabs(InterfacePalette palette)
    {
        if (settingsLayout != null)
        {
            settingsLayout.ApplyTabs(activeTab);
            return;
        }
        foreach (Image tab in new[] { audioTabBtn, displayTabBtn, gameplayTabBtn, customTabBtn })
        {
            if (tab == null) continue;
            bool active = tab == activeTab;
            tab.color = active ? tabActiveColor : tabInactiveColor;
            TMP_Text label = tab.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.color = active ? palette.TabInk : palette.Ink;
        }
    }
}
