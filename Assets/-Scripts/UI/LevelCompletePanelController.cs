using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
        displayedNextChallengeLoadError = null;
        if (levelResultTMP != null)
            levelResultTMP.text = $"Level {challengeIndex + 1:D2} - {levelName}\ncleared!";
        if (starsTMP != null)
            starsTMP.text = ChallengeProgression.GetStarDisplay(stars);
        if (timeSpentTMP != null)
            timeSpentTMP.text = $"Time: {totalTime:F2}s";
        if (retriesTMP != null)
            retriesTMP.text = $"retries: {totalErrors}";

        gameObject.SetActive(true);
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
        levelResultTMP.text += "\n" + detail;
    }

    private void HandleEnter()
    {
        if (!panelActive) return;
        GameCoordinator coordinator = FindAnyObjectByType<GameCoordinator>();
        InputHandler input = Services.Get<InputHandler>();
        if ((coordinator != null && coordinator.IsHubVisible)
            || (input != null && !input.CanRunOwnedModalConfirmation(this)))
            return;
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
    }

    private void ShowNextChallengeLoadError(string error)
    {
        string detail = string.IsNullOrWhiteSpace(error)
            ? "The next challenge could not be loaded."
            : error.Replace('<', '‹').Replace('>', '›');
        if (levelResultTMP != null && displayedNextChallengeLoadError != detail)
        {
            levelResultTMP.text += "\n\nNext challenge unavailable: " + detail
                + "\nReturn to Challenges to choose another list.";
            displayedNextChallengeLoadError = detail;
        }
        Debug.LogWarning("[LevelCompletePanelController] " + detail);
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
