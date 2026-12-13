#if UNITY_EDITOR
using PlayerPrefs = FellowshipEditorPrefs;
#endif
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SecondaryPanelStyle;

/// <summary>
/// Shows when a challenge level is fully cleared.
/// Activated by LevelPanelController when AllPhasesCompleted fires.
/// Displays "Level 01 - Wildlife\ncleared!" + star rating + retries.
/// Only Enter is accepted — loads the next challenge.
/// </summary>
public class LevelCompletePanelController : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI levelResultTMP; // "Level 01 - Wildlife\ncleared!"
    [SerializeField] private TextMeshProUGUI starsTMP;       // "★★★"
    [SerializeField] private TextMeshProUGUI timeSpentTMP;   // "Time: 12.34s"
    [SerializeField] private TextMeshProUGUI retriesTMP;     // "retries: 3"
    [SerializeField] private Button returnToChallengesButton;
    [SerializeField] private WordListHubGameBridge wordListHubBridge;

    private bool panelActive;
    private string displayedNextChallengeLoadError;
    private TextMeshProUGUI levelStatus;
    private TextMeshProUGUI resultDetails;
#if UNITY_EDITOR || UNITY_WEBGL || FELLOWSHIP_REVIEW
    private TMP_Text reviewNextLabel;
    private bool reviewLastChallenge;
#endif

    private void Awake()
    {
        if (transform is not RectTransform root || levelResultTMP == null) return;
        var dim = root.Find("BG") as RectTransform;
        if (dim != null)
        {
            Stretch(dim);
            Paint(dim.GetComponent<Image>(), Dim, true);
        }

        var card = CreateRect(root, "Result card");
        card.gameObject.AddComponent<Image>();
        Card(root, card, 1096, 777, false);
        Plate(card, "Result header", Paper, 0, 0, 1096, 309);
        Plate(card, "Stat divider", Edge, 547, 358, 2, 144);
        Plate(card, "Footer divider", Edge, 74, 612, 948, 2);

        levelStatus = Label(card, "Level status", "", 38, 24, 1020, 58, 31, Muted, FontStyles.Normal,
            TextAlignmentOptions.Center, PixelFont);
        RestyleResultLabel(levelResultTMP, card, 38, 81, 1020, 118, 87, Ink);
        levelResultTMP.font = BodyFont ?? levelResultTMP.font;
        Fit(levelResultTMP, 28, 87);
        RestyleResultLabel(starsTMP, card, 38, 194, 1020, 100, 75, Accent);
        if (starsTMP != null) starsTMP.characterSpacing = 14;
        Label(card, "Time label", "TIME", 94, 353, 452, 49, 28, Muted, align: TextAlignmentOptions.Center, font: PixelFont);
        Label(card, "Retries label", "RETRIES", 550, 353, 452, 49, 28, Muted, align: TextAlignmentOptions.Center, font: PixelFont);
        RestyleResultLabel(timeSpentTMP, card, 94, 406, 452, 95, 68, Ink);
        RestyleResultLabel(retriesTMP, card, 550, 406, 452, 95, 68, Ink);
        if (timeSpentTMP != null) timeSpentTMP.font = BodyFont ?? timeSpentTMP.font;
        if (retriesTMP != null) retriesTMP.font = BodyFont ?? retriesTMP.font;
        resultDetails = Label(card, "Result details", "", 74, 508, 948, 104, 24, Error,
            FontStyles.Normal, TextAlignmentOptions.TopLeft, BodyFont);
        resultDetails.textWrappingMode = TextWrappingModes.Normal;
        resultDetails.richText = false;
        Fit(resultDetails, 14, 24);

        if (returnToChallengesButton != null)
        {
            returnToChallengesButton.transform.SetParent(card, false);
            Position(returnToChallengesButton.transform as RectTransform, 74, 623, 348, 86);
            Key(returnToChallengesButton, fontSize: 28);
        }

        var nextHint = root.Find("NextTMP");
        var next = CreateRect(card, "Next level");
        Position(next, 440, 623, 582, 86);
        next.gameObject.AddComponent<Image>();
        var nextButton = next.gameObject.AddComponent<Button>();
        nextButton.navigation = new Navigation { mode = Navigation.Mode.None };
        if (nextHint != null && nextHint.TryGetComponent(out TextMeshProUGUI nextLabel))
        {
            nextHint.SetParent(next, false);
            nextLabel.font = BodyFont ?? nextLabel.font;
            nextLabel.text = "Next level  [Enter]";
        }
        else
        {
            Label(next, "Label", "Next level  [Enter]", 0, 0, 582, 86, 28, Ink);
        }
        Key(nextButton, true, fontSize: 30);
#if UNITY_EDITOR || UNITY_WEBGL || FELLOWSHIP_REVIEW
        reviewNextLabel = nextButton.GetComponentInChildren<TMP_Text>();
#endif
        nextButton.onClick.AddListener(HandleEnter);
    }

    private static void RestyleResultLabel(TextMeshProUGUI label, Transform card, float x, float y,
        float width, float height, float size, Color color)
    {
        if (label == null) return;
        label.transform.SetParent(card, false);
        Position(label.rectTransform, x, y, width, height);
        Text(label, size, color, FontStyles.Bold, TextAlignmentOptions.Center);
    }

    void OnEnable()
    {
        if (Services.Get<InputHandler>() != null)
            Services.Get<InputHandler>().OnEnterPressed += HandleEnter;
        if (returnToChallengesButton != null)
            returnToChallengesButton.onClick.AddListener(ReturnToChallenges);
    }

    void OnDisable()
    {
        if (Services.Get<InputHandler>() != null)
        {
            Services.Get<InputHandler>().OnEnterPressed -= HandleEnter;
            Services.Get<InputHandler>().SetGameplayBlocked(this, false);
        }
        if (returnToChallengesButton != null)
            returnToChallengesButton.onClick.RemoveListener(ReturnToChallenges);
    }

    /// <summary>Called by GameCoordinator when a challenge is completed.</summary>
    public void Show(string levelName, int stars, float totalTime, int challengeIndex, int totalErrors)
    {
        // The panel starts inactive in the scene, so create the view before filling it.
        gameObject.SetActive(true);
        displayedNextChallengeLoadError = null;
        if (resultDetails != null) resultDetails.text = "";
#if UNITY_EDITOR || UNITY_WEBGL || FELLOWSHIP_REVIEW
        reviewLastChallenge = challengeIndex + 1 >= LevelWordListProvider
            .ScanDirectory(LevelWordListProvider.GetChallengeDirectory()).Count;
        if (reviewNextLabel != null) reviewNextLabel.text = reviewLastChallenge
            ? "Play again  [Enter]" : "Next level  [Enter]";
#endif
        if (levelStatus != null) levelStatus.text = $"LEVEL {challengeIndex + 1:D2}    /    CLEARED";
        if (levelResultTMP != null)
            levelResultTMP.text = levelStatus == null ? $"Level {challengeIndex + 1:D2} - {levelName}\ncleared!" : levelName;
        if (starsTMP != null)
            starsTMP.text = ChallengeProgression.GetStarDisplay(stars);
        if (timeSpentTMP != null)
            timeSpentTMP.text = levelStatus == null ? $"Time: {totalTime:F2}s" : $"{totalTime:F2} s";
        if (retriesTMP != null)
            retriesTMP.text = levelStatus == null ? $"retries: {totalErrors}" : totalErrors.ToString();

        panelActive = true;

        if (Services.Get<InputHandler>() != null)
            Services.Get<InputHandler>().SetGameplayBlocked(this, true, true);
    }

    public void ShowRecordPersistenceError(string error)
    {
        if (levelResultTMP == null) return;
        string detail = string.IsNullOrWhiteSpace(error)
            ? "The progress record could not be saved."
            : "Progress record not saved: " + error.Replace('<', '‹').Replace('>', '›');
        AppendResultDetail(detail);
    }

    private void HandleEnter()
    {
        if (!panelActive) return;
        GameCoordinator coordinator = FindAnyObjectByType<GameCoordinator>();
        InputHandler input = Services.Get<InputHandler>();
        if ((coordinator != null && coordinator.IsHubVisible)
            || (input != null && !input.CanRunOwnedModalConfirmation(this)))
            return;
#if UNITY_EDITOR || UNITY_WEBGL || FELLOWSHIP_REVIEW
        if (reviewLastChallenge)
        {
            var manager = Services.Get<PhaseManager>();
            if (manager != null && manager.ActiveProvider != null && manager.LoadWordList(manager.ActiveProvider))
                CloseResultPanel();
            else
                ReturnToChallenges();
            return;
        }
#endif
        LoadNextChallenge();
    }

    /// <summary>Dismisses the legacy completion overlay when the production Hub takes focus.</summary>
    public void HideForHub()
    {
        panelActive = false;
        if (Services.Get<InputHandler>() != null)
            Services.Get<InputHandler>().SetGameplayBlocked(this, false);
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }

    public void ReturnToChallenges()
    {
        if (!panelActive || wordListHubBridge == null) return;
        HideForHub();
        wordListHubBridge.ShowChallenges();
    }

    private void LoadNextChallenge()
    {
        var phaseManager = Services.Get<PhaseManager>();
        if (phaseManager == null)
        {
            CloseResultPanel();
            return;
        }

        var currentProvider = phaseManager.ActiveProvider as LevelWordListProvider;
        string trackPrefix = ChallengeTrackResolver.GetTrackPrefixForChallengeProvider(currentProvider);
        if (trackPrefix == null)
        {
            CloseResultPanel();
            Services.Get<GameStateManager>().TransitionTo(GameState.Idle);
            return;
        }

        var challenges = ChallengeTrackResolver.FilterByTrack(
            LevelWordListProvider.ScanDirectory(LevelWordListProvider.GetChallengeDirectory()),
            trackPrefix);
        if (!phaseManager.AllowChineseAndMixed)
            challenges.RemoveAll(challenge => !phaseManager.CanLoadWordList(challenge));

        int currentIdx = FindChallengeIndex(phaseManager.ActiveProvider, challenges);
        int nextIdx = currentIdx + 1;

        int unlockedCount = ChallengeProgression.GetUnlockedCountForTrack(trackPrefix);
        LevelPanelController panel = LevelPanelController.Instance;
        if (panel == null)
            panel = FindFirstObjectByType<LevelPanelController>(FindObjectsInactive.Include);
        int legacyCap = panel != null ? panel.LegacyChallengeCap : ChallengeProgression.MaxUnlockableLevel;
        bool legacyUnlockAll = panel != null && panel.LegacyUnlockAllChallenges;

        if (nextIdx < challenges.Count && ChallengeAccessPolicy.CanEnterChallenge(
            phaseManager.ActiveProfile, nextIdx, unlockedCount, legacyCap, legacyUnlockAll))
        {
            LevelMode previousMode = phaseManager.CurrentLevelMode;
            phaseManager.CurrentLevelMode = LevelMode.Challenge;
            if (!phaseManager.LoadWordList(challenges[nextIdx]))
            {
                phaseManager.CurrentLevelMode = previousMode;
                ShowNextChallengeLoadError(phaseManager.LastLoadError);
                return;
            }

            // Persist so game restores this level on next launch
            PlayerPrefs.SetString("LevelPanel_LastPath", challenges[nextIdx].FilePath);
            PlayerPrefs.Save();
        }
        else
        {
            CloseResultPanel();
            Services.Get<GameStateManager>().TransitionTo(GameState.Idle);
            return;
        }

        CloseResultPanel();
#if UNITY_EDITOR || UNITY_WEBGL || FELLOWSHIP_REVIEW
        if (wordListHubBridge != null)
            wordListHubBridge.ShowChallengeTitle(phaseManager.ActiveProvider.DisplayName);
#endif
    }

    private void ShowNextChallengeLoadError(string error)
    {
        string detail = string.IsNullOrWhiteSpace(error)
            ? "The next challenge could not be loaded."
            : error.Replace('<', '‹').Replace('>', '›');
        if (levelResultTMP != null && displayedNextChallengeLoadError != detail)
        {
            AppendResultDetail("Next challenge unavailable: " + detail
                + "\nReturn to Challenges to choose another list.");
            displayedNextChallengeLoadError = detail;
        }
        Debug.LogWarning("[LevelCompletePanelController] " + detail);
    }

    private void AppendResultDetail(string detail)
    {
        var target = resultDetails != null ? resultDetails : levelResultTMP;
        if (target == null) return;
        target.text = string.IsNullOrEmpty(target.text) ? detail : target.text + "\n" + detail;
    }

    private void CloseResultPanel()
    {
        panelActive = false;
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
        if (Services.Get<InputHandler>() != null)
            Services.Get<InputHandler>().SetGameplayBlocked(this, false);
    }

    private int FindChallengeIndex(IWordListProvider provider, List<LevelWordListProvider> challenges)
    {
        if (provider == null || !(provider is LevelWordListProvider lvlProvider)) return -1;
        return ChallengeTrackResolver.FindIndex(lvlProvider, challenges);
    }
}
