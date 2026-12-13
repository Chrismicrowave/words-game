#if UNITY_EDITOR
using PlayerPrefs = FellowshipEditorPrefs;
#endif
// Assets/-Scripts/UI/UIController.cs
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using SFB;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class UIController : MonoBehaviour
{
    [Header("Text Displays")]
    [SerializeField] private TextMeshProUGUI targetTextUI;
    [SerializeField] private TextMeshProUGUI matchedTextUI;
    [SerializeField] private TextMeshProUGUI statusTextUI;

    [Header("Cursor Blink")]
    [SerializeField] private float cursorBlinkInterval = 0.5f;
    private float blinkTimer;
    private bool showCursor = true;

    [Header("Phase Input")]
    [SerializeField] private TMP_InputField phaseInputField;
    [SerializeField] private Color inputFieldActiveColor = Color.white;
    [SerializeField] private Color inputFieldInactiveColor = new Color(0.75f, 0.75f, 0.75f, 1f);
    [SerializeField] private GameObject phaseInputFocusBorder;

    [Header("Delete Animation")]
    [SerializeField] private float deleteDelayBetweenLetters = 0.05f;
    [SerializeField] private AudioManager audioKeys;

    [Header("Action Prompt")]
    [SerializeField] private bool showActionPrompt = true;

    [Header("Panel Toggles")]
    [SerializeField] private MenuAnimOnOff wordsPanelAnim;
    [SerializeField] private MenuAnimOnOff timerPanelAnim;

    [Header("Info / Rules")]
    [SerializeField] private GameObject instructionPanel;
    private bool _infoPanelOn;

    [Header("Settings")]
    [SerializeField] private SettingsPanelController settingsPanel;

    private PhaseManager phaseNavigationManager;
    private PhaseManager wordListWarningManager;
    private Button challengeJumpButton;
    private Button challengeMoveUpButton;
    private Button challengeMoveDownButton;
    private bool challengeOrderButtonsResolved;
    private bool challengeOrderButtonsHaveBaseline;
    private bool challengeJumpButtonBaseline;
    private bool challengeMoveUpButtonBaseline;
    private bool challengeMoveDownButtonBaseline;
    private bool hasAppliedChallengeOrderState;
    private bool lastChallengeOrderState;

    [Header("Import / Export")]
    [SerializeField] private Button importBtn;
    [SerializeField] private Button exportBtn;

    [Header("Sub-managers")]
    [SerializeField] private PhaseListUIManager phaseListUIManager;
    [SerializeField] private WordListTabManager wordListTabManager;

    [Header("Chinese Language")]
    [SerializeField] private ChineseDisplayController chineseDisplay;

    [Header("Level Panel")]
    [SerializeField] private GameObject levelPanel;
    [SerializeField] private WordListHubGameBridge wordListHubBridge;

    [Header("Word List Limit Prompt")]
    [FormerlySerializedAs("demoCustomLimitPrompt")]
    [SerializeField] private GameObject limitPrompt;
    [FormerlySerializedAs("demoPromptDuration")]
    [SerializeField] private float limitPromptDuration = 2f;

    private const string WordsPanelPrefKey = "WordsPanelOn";
    private const string TimerPanelPrefKey = "TimerPanelOn";
    private const string InfoPanelPrefKey  = "InfoPanelOn";

    private WordEngine wordEngine;
    private SettingsManager actionPromptSettings;
    private Coroutine deleteAnimCoroutine;
    private int importRequestGeneration;
    private Color matchedTextOriginalColor;
    private Color phaseInputTextOriginalColor;

    void OnEnable()
    {
        BindPhaseNavigationManager();
        BindWordListLoadWarning();
        if (Services.Get<GameStateManager>() != null)
        {
            Services.Get<GameStateManager>().OnStepProcessed     += HandleStepProcessed;
            Services.Get<GameStateManager>().OnPhaseCompleted    += HandlePhaseCompleted;
            Services.Get<GameStateManager>().OnPhaseFailed       += HandlePhaseFailed;
            Services.Get<GameStateManager>().OnPhaseRestarted    += HandleRestart;
            Services.Get<GameStateManager>().OnGameReset         += HandleGameReset;
            Services.Get<GameStateManager>().OnAllPhasesCompleted += HandleAllComplete;
        }
    }

    void OnDisable()
    {
        importRequestGeneration++;
        UnbindWordListLoadWarning();
        if (phaseNavigationManager != null)
        {
            phaseNavigationManager.OnWordListChanged -= RefreshChallengeOrderButtons;
            phaseNavigationManager.OnLevelModeChanged -= RefreshChallengeOrderButtons;
            phaseNavigationManager = null;
        }

        if (Services.Get<GameStateManager>() != null)
        {
            Services.Get<GameStateManager>().OnStepProcessed     -= HandleStepProcessed;
            Services.Get<GameStateManager>().OnPhaseCompleted    -= HandlePhaseCompleted;
            Services.Get<GameStateManager>().OnPhaseFailed       -= HandlePhaseFailed;
            Services.Get<GameStateManager>().OnPhaseRestarted    -= HandleRestart;
            Services.Get<GameStateManager>().OnGameReset         -= HandleGameReset;
            Services.Get<GameStateManager>().OnAllPhasesCompleted -= HandleAllComplete;
        }
    }

    void Start()
    {
        OnDisable();
        OnEnable();
        AttachHudLevelButtonSounds();
#if UNITY_EDITOR || UNITY_WEBGL || FELLOWSHIP_REVIEW
        // Keep multi-line quotes below the rules. TMP fits the text inside this runtime-only box.
        if (targetTextUI != null && targetTextUI.enableAutoSizing)
        {
            var box = targetTextUI.rectTransform;
            box.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Min(box.rect.height, 196f));
        }
#endif

        actionPromptSettings = Services.Get<SettingsManager>();
        if (actionPromptSettings != null)
        {
            actionPromptSettings.OnSettingsChanged -= HandleActionPromptSettingsChanged;
            actionPromptSettings.OnSettingsChanged += HandleActionPromptSettingsChanged;
            ApplyActionPromptSetting();
        }
        else
        {
            showActionPrompt = PlayerPrefs.GetInt(
                SettingsManager.KeyActionPrompts, showActionPrompt ? 1 : 0) == 1;
        }

        if (LevelPanelController.Instance != null)
        {
            if (importBtn != null) importBtn.gameObject.SetActive(LevelPanelController.Instance.ShouldShowImportButton);
            if (exportBtn != null) exportBtn.gameObject.SetActive(LevelPanelController.Instance.ShouldShowExportButton);
        }

        ApplyHudPanelPreferences();
    }

    private void ApplyHudPanelPreferences()
    {
        if (wordsPanelAnim != null)
        {
            bool wordsOn = PlayerPrefs.GetInt(WordsPanelPrefKey, 0) == 1;
            if (wordsOn)
            {
                wordsPanelAnim.On();
                if (EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(null);
            }
            else
            {
                wordsPanelAnim.Off();
            }
        }

        // Restore Timer panel state
        if (timerPanelAnim != null)
        {
            bool timerOn = PlayerPrefs.GetInt(TimerPanelPrefKey, 0) == 1;
            if (timerOn) timerPanelAnim.On(); else timerPanelAnim.Off();
        }

        // Restore Info panel state
        _infoPanelOn = PlayerPrefs.GetInt(InfoPanelPrefKey, 1) == 1;
        if (instructionPanel != null)
            instructionPanel.SetActive(_infoPanelOn);
    }

    private void HandleActionPromptSettingsChanged()
    {
        ApplyActionPromptSetting();
        ApplyHudPanelPreferences();
    }

    private void ApplyActionPromptSetting()
    {
        if (actionPromptSettings == null) return;

        showActionPrompt = actionPromptSettings.ShowActionPrompts;
        if (wordEngine != null)
            UpdateTextDisplay();
    }

    void OnDestroy()
    {
        importRequestGeneration++;
        if (actionPromptSettings != null)
            actionPromptSettings.OnSettingsChanged -= HandleActionPromptSettingsChanged;
    }

    public void Initialize(WordEngine engine)
    {
        wordEngine = engine;
        matchedTextOriginalColor = matchedTextUI.color;
        if (phaseInputField != null)
            phaseInputTextOriginalColor = phaseInputField.textComponent.color;
        phaseListUIManager?.RefreshPhaseList();
        BindPhaseNavigationManager();
        RefreshChallengeOrderButtons();
    }

    private void BindPhaseNavigationManager()
    {
        PhaseManager currentManager = Services.Get<PhaseManager>();
        if (phaseNavigationManager == currentManager)
        {
            RefreshChallengeOrderButtons();
            return;
        }

        if (phaseNavigationManager != null)
        {
            phaseNavigationManager.OnWordListChanged -= RefreshChallengeOrderButtons;
            phaseNavigationManager.OnLevelModeChanged -= RefreshChallengeOrderButtons;
        }

        phaseNavigationManager = currentManager;
        if (phaseNavigationManager != null)
        {
            phaseNavigationManager.OnWordListChanged += RefreshChallengeOrderButtons;
            phaseNavigationManager.OnLevelModeChanged += RefreshChallengeOrderButtons;
        }

        hasAppliedChallengeOrderState = false;
        RefreshChallengeOrderButtons();
    }

    private void BindWordListLoadWarning()
    {
        PhaseManager currentManager = Services.Get<PhaseManager>();
        if (wordListWarningManager == currentManager) return;

        UnbindWordListLoadWarning();
        wordListWarningManager = currentManager;
        if (wordListWarningManager != null)
            wordListWarningManager.OnWordListLoadWarning += HandleWordListLoadWarning;
    }

    private void UnbindWordListLoadWarning()
    {
        if (wordListWarningManager != null)
            wordListWarningManager.OnWordListLoadWarning -= HandleWordListLoadWarning;
        wordListWarningManager = null;
    }

    private void HandleWordListLoadWarning(string warning)
    {
        if (!string.IsNullOrWhiteSpace(warning))
            ShowLimitPrompt(warning);
    }

    private void RefreshChallengeOrderButtons()
    {
        if (phaseNavigationManager == null) return;
        if (!challengeOrderButtonsResolved)
            ResolveChallengeOrderButtons();
        if (!challengeOrderButtonsResolved) return;

        bool canNavigate = phaseNavigationManager.CanJumpToPhase;
        if (hasAppliedChallengeOrderState && lastChallengeOrderState == canNavigate) return;

        challengeJumpButton.interactable = challengeJumpButtonBaseline && canNavigate;
        challengeMoveUpButton.interactable = challengeMoveUpButtonBaseline && canNavigate;
        challengeMoveDownButton.interactable = challengeMoveDownButtonBaseline && canNavigate;
        lastChallengeOrderState = canNavigate;
        hasAppliedChallengeOrderState = true;
    }

    private void ResolveChallengeOrderButtons()
    {
        if (phaseListUIManager == null) return;

        Transform root = phaseListUIManager.transform.root;
        if (root == null) return;

        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (!object.ReferenceEquals(button.onClick.GetPersistentTarget(i), this)) continue;

                string methodName = button.onClick.GetPersistentMethodName(i);
                if (methodName == nameof(OnSwapPhaseClicked) && challengeJumpButton == null)
                    challengeJumpButton = button;
                else if (methodName == nameof(OnMovePhaseUpClicked) && challengeMoveUpButton == null)
                    challengeMoveUpButton = button;
                else if (methodName == nameof(OnMovePhaseDownClicked) && challengeMoveDownButton == null)
                    challengeMoveDownButton = button;
            }
        }

        challengeOrderButtonsResolved = challengeJumpButton != null
            && challengeMoveUpButton != null
            && challengeMoveDownButton != null;
        if (!challengeOrderButtonsResolved || challengeOrderButtonsHaveBaseline) return;

        challengeJumpButtonBaseline = challengeJumpButton.interactable;
        challengeMoveUpButtonBaseline = challengeMoveUpButton.interactable;
        challengeMoveDownButtonBaseline = challengeMoveDownButton.interactable;
        challengeOrderButtonsHaveBaseline = true;
    }

    /// <summary>
    /// Called by GameCoordinator when a Chinese phase is loaded.
    /// Rebuilds both the matched and target cell layouts.
    /// </summary>
    public void RebuildChineseDisplays(ChinesePhaseData data)
    {
        chineseDisplay?.RebuildForChinese(data);
    }

    /// <summary>
    /// Called by GameCoordinator for every phase (English, Chinese, or Mixed).
    /// </summary>
    public void RebuildMixedDisplays(MixedPhaseParser.MixedPhaseResult parsed)
    {
        chineseDisplay?.RebuildForMixed(parsed);
    }

    void Update()
    {
        bool phaseFieldFocused = phaseInputField != null
            && EventSystem.current != null
            && EventSystem.current.currentSelectedGameObject == phaseInputField.gameObject;

        if (phaseInputField != null)
            phaseInputField.GetComponent<Image>().color = phaseFieldFocused
                ? inputFieldActiveColor
                : inputFieldInactiveColor;

        if (phaseInputFocusBorder != null)
            phaseInputFocusBorder.SetActive(phaseFieldFocused);

        if (phaseFieldFocused)
        {
            matchedTextUI.color = new Color(0.45f, 0.45f, 0.45f, 1f);
            phaseInputField.textComponent.color = Color.white;
            if (showCursor)
            {
                showCursor = false;
                UpdateTextDisplay();
            }
        }
        else
        {
            matchedTextUI.color = matchedTextOriginalColor;
            phaseInputField.textComponent.color = phaseInputTextOriginalColor;
            blinkTimer += Time.deltaTime;
            if (blinkTimer >= cursorBlinkInterval)
            {
                blinkTimer = 0f;
                showCursor = !showCursor;
                UpdateTextDisplay();
            }
        }
    }

    public void UpdateTextDisplay()
    {
        if (wordEngine == null) return;

        bool useCellDisplay = chineseDisplay != null && chineseDisplay.IsShowingCells;

        if (useCellDisplay)
        {
            matchedTextUI.gameObject.SetActive(false);
            targetTextUI.gameObject.SetActive(false);
            chineseDisplay.SetVisible(true);
            chineseDisplay.UpdateProgress(wordEngine.MatchedLength);
        }
        else
        {
            targetTextUI.gameObject.SetActive(true);
            matchedTextUI.gameObject.SetActive(true);
            chineseDisplay?.SetVisible(false);
            targetTextUI.text = wordEngine.TargetText;
            matchedTextUI.text = wordEngine.GetDisplayText(showCursor);
        }

        if (showActionPrompt && Services.Get<GameStateManager>().CurrentState == GameState.Playing)
        {
            string prompt = BuildActionPrompt();
            if (!string.IsNullOrEmpty(prompt))
                statusTextUI.text = prompt;
        }
    }

    private void HandleStepProcessed(StepResult result, Step step)
    {
        UpdateTextDisplay();
        if (result == StepResult.Failed)
            statusTextUI.text = BuildFailureMessage();
    }

    private void HandlePhaseCompleted()
    {
        statusTextUI.text = LocalizationService.Get("Gameplay", "Gameplay.PhaseComplete");
    }

    private void HandlePhaseFailed()
    {
        statusTextUI.text = BuildFailureMessage();
    }

    private void HandleRestart()
    {
        if (deleteAnimCoroutine != null)
            StopCoroutine(deleteAnimCoroutine);
        deleteAnimCoroutine = StartCoroutine(DeleteTextAnim());
    }

    private void HandleGameReset()
    {
        HandleRestart();
    }

    private void HandleAllComplete()
    {
        targetTextUI.text  = "";
        matchedTextUI.text = "";
        statusTextUI.text  = LocalizationService.Get("Gameplay", "Gameplay.AllPhasesComplete");
    }

    // --- Phase List Button Callbacks ---

    public void OnAddPhaseClicked()
    {
        var phaseManager = Services.Get<PhaseManager>();
        if (phaseManager == null) return;

        var lp = LevelPanelController.Instance;
        if (lp != null && !lp.CanAddWords)
        {
            Debug.LogWarning("[UIController] Adding words is disabled by the active profile.");
            return;
        }

        if (lp != null && lp.IsWordLimitReached(phaseManager.TotalPhases))
        {
            ShowLimitPrompt($"Maximum of {lp.EffectiveMaxWordsPerList} words per custom list reached.");
            return;
        }

        string text = phaseInputField.text.Trim();
        if (string.IsNullOrEmpty(text)) return;

        if (!phaseManager.AllowChineseAndMixed && PhaseManager.ContainsHanCharacters(text))
        {
            const string message = "Chinese content is disabled; the word was not added.";
            Debug.LogWarning("[UIController] " + message);
            ShowLimitPrompt(message);
            return;
        }

        if (PinyinLookup.ContainsChinese(text))
        {
            if (DisplayWidthUtil.IsOverLimit(text, LanguageMode.Mixed))
            {
                WordListInputRules.TryValidatePlayableRow(text, string.Empty, LanguageMode.Mixed,
                    phaseManager.TotalPhases + 1, out string displayError);
                Debug.LogWarning("[UIController] " + displayError);
                ShowLimitPrompt(displayError);
                return;
            }

            // Open pinyin confirmation popup for any text containing Chinese characters
            chineseDisplay?.ShowPinyinPopup(text, entry =>
            {
                string display = BuildMixedDisplayWord(entry);
                string target = WordListInputRules.BuildTypeTarget(display, LanguageMode.Mixed, mixedWord: entry);
                if (!WordListInputRules.TryValidatePlayableRow(display, target, LanguageMode.Mixed,
                    phaseManager.TotalPhases + 1, out string validationError))
                {
                    Debug.LogWarning("[UIController] " + validationError);
                    ShowLimitPrompt(validationError);
                    return;
                }
                if (!phaseManager.AddMixedPhase(entry)) return;
                phaseManager.SaveCurrentList();
                phaseInputField.text = "";
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            }, () => { /* cancelled — leave input as-is */ });
        }
        else
        {
            if (!WordListInputRules.TryValidatePlayableRow(text, text, phaseManager.CurrentLanguageMode,
                phaseManager.TotalPhases + 1, out string validationError))
            {
                Debug.LogWarning("[UIController] " + validationError);
                ShowLimitPrompt(validationError);
                return;
            }

            if (!phaseManager.AddPhase(text, 0))
            {
                Debug.LogWarning("[UIController] The word list does not allow this entry; the word was not added.");
                return;
            }
            phaseManager.SaveCurrentList();
            phaseInputField.text = "";
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void ShowLimitPrompt(string message)
    {
        if (limitPrompt == null) return;
        var tmp = limitPrompt.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        if (tmp != null) tmp.text = message;
        limitPrompt.SetActive(true);
        if (this.isActiveAndEnabled)
            StartCoroutine(HideLimitPrompt());
    }

    private static string BuildMixedDisplayWord(MixedWordEntry entry)
    {
        if (entry?.segments == null) return string.Empty;
        var display = new StringBuilder();
        foreach (MixedSegmentData segment in entry.segments)
        {
            if (segment == null) continue;
            if (segment.type == "english")
                display.Append(segment.text);
            else if (segment.type == "chinese" && segment.entries != null)
                foreach (ChinesePhaseEntry phase in segment.entries)
                    if (phase != null) display.Append(phase.character);
        }
        return display.ToString();
    }

    private System.Collections.IEnumerator HideLimitPrompt()
    {
        yield return new WaitForSeconds(limitPromptDuration);
        if (limitPrompt != null)
            limitPrompt.SetActive(false);
    }

    public void OnDeletePhaseClicked()
    {
        if (LevelPanelController.Instance != null && !LevelPanelController.Instance.CanEditLists)
        {
            Debug.LogWarning("[UIController] Editing word lists is disabled by the active profile.");
            return;
        }
        if (phaseListUIManager == null || phaseListUIManager.SelectedPhaseIndex < 0) return;
        Services.Get<PhaseManager>().RemovePhase(phaseListUIManager.SelectedPhaseIndex);
        Services.Get<PhaseManager>().SaveCurrentList();
        phaseListUIManager.ClearSelection();
    }

    public void OnSwapPhaseClicked()
    {
        if (phaseListUIManager == null || phaseListUIManager.SelectedPhaseIndex < 0) return;
        PhaseManager phaseManager = Services.Get<PhaseManager>();
        if (phaseManager == null || !phaseManager.JumpToPhase(phaseListUIManager.SelectedPhaseIndex)) return;
        Services.Get<GameStateManager>().RaisePhaseRestarted();
        Services.Get<GameStateManager>().TransitionTo(GameState.Playing);
    }

    public void OnMovePhaseUpClicked()
    {
        if (LevelPanelController.Instance != null && !LevelPanelController.Instance.CanEditLists)
        {
            Debug.LogWarning("[UIController] Editing word lists is disabled by the active profile.");
            return;
        }
        if (phaseListUIManager == null || phaseListUIManager.SelectedPhaseIndex <= 0) return;
        int idx = phaseListUIManager.SelectedPhaseIndex;
        Services.Get<PhaseManager>().MovePhase(idx, idx - 1);
        Services.Get<PhaseManager>().SaveCurrentList();
        // RefreshPhaseList has already run (via OnWordListChanged); re-highlight at new position
        phaseListUIManager.SetSelectedPhaseIndex(idx - 1);
    }

    public void OnMovePhaseDownClicked()
    {
        if (LevelPanelController.Instance != null && !LevelPanelController.Instance.CanEditLists)
        {
            Debug.LogWarning("[UIController] Editing word lists is disabled by the active profile.");
            return;
        }
        if (phaseListUIManager == null || phaseListUIManager.SelectedPhaseIndex < 0
            || phaseListUIManager.SelectedPhaseIndex >= Services.Get<PhaseManager>().TotalPhases - 1) return;
        int idx = phaseListUIManager.SelectedPhaseIndex;
        Services.Get<PhaseManager>().MovePhase(idx, idx + 1);
        Services.Get<PhaseManager>().SaveCurrentList();
        // RefreshPhaseList has already run (via OnWordListChanged); re-highlight at new position
        phaseListUIManager.SetSelectedPhaseIndex(idx + 1);
    }

    // --- Panel Toggles ---

    public void OnToggleWordsClicked()
    {
        if (wordsPanelAnim == null) return;
        wordsPanelAnim.Toggle();
        bool isOn = wordsPanelAnim.GetComponent<Animator>().GetBool("ON");
        PlayerPrefs.SetInt(WordsPanelPrefKey, isOn ? 1 : 0);
        PlayerPrefs.Save();

        // Prevent auto-focus on the input field when the panel opens.
        // InputHandler.IsUIFocused() already handles blocking game input
        // while the input field is focused — no panel-level block needed.
        if (isOn && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void OnToggleTimerClicked()
    {
        if (timerPanelAnim == null) return;
        timerPanelAnim.Toggle();
        bool isOn = timerPanelAnim.GetComponent<Animator>().GetBool("ON");
        PlayerPrefs.SetInt(TimerPanelPrefKey, isOn ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void OnTogglePromptsClicked()
    {
        if (instructionPanel == null) return;
        _infoPanelOn = !_infoPanelOn;
        instructionPanel.SetActive(_infoPanelOn);
        PlayerPrefs.SetInt(InfoPanelPrefKey, _infoPanelOn ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void OnSettingsBtnClicked()
    {
        if (settingsPanel != null) settingsPanel.gameObject.SetActive(true);
    }

    public void OnPlayBtnClicked()
    {
        if (wordListHubBridge != null)
        {
            wordListHubBridge.ShowChallenges();
            return;
        }
        if (levelPanel != null) levelPanel.SetActive(true);
    }

    private void AttachHudLevelButtonSounds()
    {
        if (wordListHubBridge == null) return;

        foreach (Button button in GetComponentsInChildren<Button>(true))
        {
            if (button != null && button.gameObject.name == "LevelBtn")
                wordListHubBridge.AttachMenuClickSound(button);
        }
    }

    public void OnImportClicked()
    {
        PhaseManager phaseManager = Services.Get<PhaseManager>();
        if (phaseManager == null || phaseManager.IsPlayerDataDeletionInProgress) return;

        int requestGeneration = ++importRequestGeneration;
        int requestSceneHandle = SceneManager.GetActiveScene().handle;
        var ext = new[] { new ExtensionFilter("Text Files", "txt") };
        SynchronizationContext unityContext = SynchronizationContext.Current;
        StandaloneFileBrowser.OpenFilePanelAsync("Import Word List", "", ext, false, paths =>
        {
            if (unityContext != null && SynchronizationContext.Current != unityContext)
            {
                unityContext.Post(_ => HandleImportSelection(paths, requestGeneration, requestSceneHandle), null);
                return;
            }

            HandleImportSelection(paths, requestGeneration, requestSceneHandle);
        });
    }

    private bool IsCurrentImportRequest(int requestGeneration, int requestSceneHandle)
    {
        if (this == null) return false;

        PhaseManager phaseManager = Services.Get<PhaseManager>();
        if (phaseManager == null) return false;
        return LocalImportRequestGuard.IsCurrent(requestGeneration, importRequestGeneration,
            requestSceneHandle, SceneManager.GetActiveScene().handle, isActiveAndEnabled,
            phaseManager.IsPlayerDataDeletionInProgress);
    }

    private void HandleImportSelection(string[] paths, int requestGeneration, int requestSceneHandle)
    {
        if (!IsCurrentImportRequest(requestGeneration, requestSceneHandle)
            || paths == null
            || paths.Length == 0 || string.IsNullOrEmpty(paths[0])) return;

        var phaseManager = Services.Get<PhaseManager>();
        if (phaseManager == null) return;
        if (LevelPanelController.Instance != null && !LevelPanelController.Instance.CanImportLists)
        {
            Debug.LogWarning("[UIController] Importing custom lists is disabled by the active profile.");
            return;
        }
        if (!phaseManager.AllowChineseAndMixed &&
            !phaseManager.CanLoadWordList(new LevelWordListProvider(paths[0])))
        {
            const string message = "Chinese content is disabled; the imported list was not written or activated.";
            Debug.LogWarning("[UIController] " + message);
            ShowLimitPrompt(message);
            return;
        }

        FileWordListProvider provider;
        string importError;
        try
        {
            provider = TxtWordListImporter.ImportFromTxt(paths[0], out importError, phaseManager.CanLoadWordList);
        }
        catch (System.Exception exception)
        {
            string message = "The selected text file could not be read: " + exception.Message;
            Debug.LogWarning("[UIController] " + message);
            ShowLimitPrompt(message);
            return;
        }
        if (provider == null)
        {
            string message = string.IsNullOrWhiteSpace(importError)
                ? "The import was rejected; no files were written."
                : importError + " No files were written.";
            Debug.LogWarning("[UIController] " + message);
            ShowLimitPrompt(message);
            return;
        }
        if (!phaseManager.LoadWordList(provider))
        {
            string message = phaseManager.LastLoadError ?? "The imported list could not be activated.";
            Debug.LogWarning("[UIController] " + message);
            ShowLimitPrompt(message);
            return;
        }

        // The browser callback may be off-thread, so HandleImportSelection first dispatches it
        // to Unity's captured synchronization context before touching UI, services, or PlayerPrefs.
        wordListTabManager?.SetMyListProvider(provider);
        wordListTabManager?.SaveMyListPath(provider.FilePath);
    }

    public void OnExportClicked()
    {
        if (LevelPanelController.Instance != null && !LevelPanelController.Instance.CanExportLists)
        {
            Debug.LogWarning("[UIController] Exporting custom lists is disabled by the active profile.");
            return;
        }
        var provider = Services.Get<PhaseManager>().ActiveProvider;
        string defaultName = (provider?.DisplayName ?? "wordlist").Replace(" ", "_");
        // Snapshot the display words from PhaseManager — provider.GetWords() may be empty for
        // Chinese/Mixed lists where the provider stores chineseWords/mixedWords, not words[].
        // PhaseManager.Words is always the rebuilt display list populated by LoadWordList().
        var words = new System.Collections.Generic.List<string>(Services.Get<PhaseManager>().Words);
        var ext = new[] { new ExtensionFilter("Text Files", "txt") };
        StandaloneFileBrowser.SaveFilePanelAsync("Export Word List", "", defaultName, ext, path =>
        {
            if (string.IsNullOrEmpty(path)) return;
            System.IO.File.WriteAllLines(path, words);
        });
    }

    // --- Delete Text Animation ---

    private IEnumerator DeleteTextAnim()
    {
        string currentDisplayText = matchedTextUI.text;
        string visibleText = Regex.Replace(currentDisplayText, "<.*?>", string.Empty);

        if (string.IsNullOrEmpty(visibleText))
        {
            UpdateTextDisplay();
            yield break;
        }

        audioKeys.PlaySound(audioKeys.released);

        char[] textChars = visibleText.ToCharArray();

        for (int i = textChars.Length - 1; i >= 0; i--)
        {
            if (textChars[i] == '_' || textChars[i] == ' ')
                continue;

            textChars[i] = '_';

            string newText = RebuildWithOriginalFormatting(currentDisplayText, new string(textChars));
            matchedTextUI.text = newText;
            matchedTextUI.ForceMeshUpdate();

            if (i > 0)
                audioKeys.PlaySound(audioKeys.released);

            yield return new WaitForSeconds(deleteDelayBetweenLetters);
        }

        UpdateTextDisplay();
    }

    private string RebuildWithOriginalFormatting(string originalText, string newContent)
    {
        var tags = new List<(int pos, string tag)>();
        var matches = Regex.Matches(originalText, "<.*?>");
        foreach (Match match in matches)
            tags.Add((match.Index, match.Value));

        StringBuilder result = new StringBuilder();
        int contentIndex = 0;

        for (int i = 0; i < originalText.Length; i++)
        {
            var currentTag = tags.Find(t => t.pos == i);
            if (currentTag.tag != null)
            {
                result.Append(currentTag.tag);
                i += currentTag.tag.Length - 1;
            }
            else if (contentIndex < newContent.Length)
            {
                char c = newContent[contentIndex++];
                result.Append(c == '_' && originalText[i] == ' ' ? ' ' : c);
            }
        }

        return result.ToString();
    }

    private string BuildFailureMessage()
    {
        string verbKey = wordEngine.FailedExpectedAction == "hold"
            ? "Gameplay.VerbHoldLower" : "Gameplay.VerbReleaseLower";
        string verb = LocalizationService.Get("Gameplay", verbKey);
        var args = new Dictionary<string, object>
        {
            { "action", verb },
            { "key",    wordEngine.FailedExpectedKey },
            { "got",    wordEngine.FailedGotKey }
        };
        return LocalizationService.GetSmart("Gameplay", "Gameplay.ExpectedTo", args)
             + LocalizationService.Get("Gameplay", "Gameplay.FailureSuffix");
    }

    private string BuildActionPrompt()
    {
        if (wordEngine == null || wordEngine.IsComplete) return "";
        string verbKey = wordEngine.CurrentStepAction == StepAction.Hold
            ? "Gameplay.VerbHold" : "Gameplay.VerbRelease";
        string verb = LocalizationService.Get("Gameplay", verbKey);
        var args = new Dictionary<string, object>
        {
            { "action", verb },
            { "key",    wordEngine.CurrentStepLetter }
        };
        return LocalizationService.GetSmart("Gameplay", "Gameplay.ActionPrompt", args);
    }

}

internal static class LocalImportRequestGuard
{
    internal static bool IsCurrent(int requestGeneration, int activeGeneration,
        int requestSceneHandle, int activeSceneHandle, bool ownerEnabled, bool deletionInProgress)
    {
        return ownerEnabled
            && requestGeneration == activeGeneration
            && requestSceneHandle == activeSceneHandle
            && !deletionInProgress;
    }
}
